using System.Text.Json;
using ExpenseSplit.Application.Authentication;
using ExpenseSplit.Application.Ledgers;
using ExpenseSplit.Application.Settlements;
using ExpenseSplit.Contracts.Settlements;
using ExpenseSplit.Domain.Auditing;
using ExpenseSplit.Domain.Common;
using ExpenseSplit.Domain.Expenses;
using ExpenseSplit.Domain.Ledgers;
using ExpenseSplit.Domain.Settlements;
using ExpenseSplit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ExpenseSplit.Infrastructure.Settlements;

public sealed class SettlementService(
    ExpenseSplitDbContext db,
    ILedgerWriteLock ledgerWriteLock) : ISettlementService
{
    public async Task<LedgerServiceResult<SettlementDashboardResponse>> GetDashboardAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var ledgers = await db.LedgerMemberships.AsNoTracking()
            .Where(x => x.UserId == userId && x.Status == MembershipStatus.Active)
            .Join(db.Ledgers.AsNoTracking(), x => x.LedgerId, x => x.Id,
                (membership, ledger) => new
                {
                    ledger.Id,
                    ledger.Name,
                    ledger.Status,
                    Role = membership.Role
                })
            .Where(x => x.Status == LedgerStatus.Active || x.Status == LedgerStatus.Archived)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        if (ledgers.Count == 0)
        {
            return LedgerServiceResult<SettlementDashboardResponse>.Success(
                new SettlementDashboardResponse([], 0, 0m));
        }

        var ledgerIds = ledgers.Select(x => x.Id).ToArray();
        var expenses = await db.ExpenseEntries.AsNoTracking()
            .Where(x => ledgerIds.Contains(x.LedgerId) && x.Status == EntryStatus.Active)
            .GroupBy(x => x.LedgerId)
            .Select(group => new
            {
                LedgerId = group.Key,
                Count = group.Count(),
                Amount = group.Sum(x => x.Amount)
            })
            .ToDictionaryAsync(x => x.LedgerId, cancellationToken);

        var summaries = ledgers.Select(ledger =>
        {
            expenses.TryGetValue(ledger.Id, out var expense);
            return new SettlementDashboardLedgerResponse(
                ledger.Id,
                ledger.Name,
                ledger.Role.ToString(),
                expense?.Count ?? 0,
                expense?.Amount ?? 0m,
                ledger.Status == LedgerStatus.Active && CanSettle(ledger.Role));
        }).ToArray();

        return LedgerServiceResult<SettlementDashboardResponse>.Success(new SettlementDashboardResponse(
            summaries,
            summaries.Sum(x => x.PendingEntryCount),
            summaries.Sum(x => x.PendingAmount)));
    }

    public async Task<LedgerServiceResult<SettlementPreviewResponse>> GetPreviewAsync(
        Guid ledgerId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var access = await GetLedgerAccessAsync(ledgerId, userId, cancellationToken);
        if (access is null)
        {
            return Failure<SettlementPreviewResponse>("ledger_not_found", "账本不存在或无权访问");
        }

        var snapshot = await BuildSnapshotAsync(ledgerId, cancellationToken);
        if (snapshot.Error is not null)
        {
            return Failure<SettlementPreviewResponse>("invalid_settlement_data", snapshot.Error);
        }

        return LedgerServiceResult<SettlementPreviewResponse>.Success(new SettlementPreviewResponse(
            ledgerId,
            access.Ledger.Name,
            access.Membership.Role.ToString(),
            access.Ledger.Status == LedgerStatus.Active && CanSettle(access.Membership.Role),
            snapshot.Entries.Count,
            CentsToAmount(snapshot.TotalCents),
            snapshot.Lines,
            snapshot.Transfers,
            snapshot.Entries));
    }

    public async Task<LedgerServiceResult<IReadOnlyList<SettlementReportSummaryResponse>>> ListReportsAsync(
        Guid ledgerId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (await GetLedgerAccessAsync(ledgerId, userId, cancellationToken) is null)
        {
            return Failure<IReadOnlyList<SettlementReportSummaryResponse>>(
                "ledger_not_found", "账本不存在或无权访问");
        }

        var reportRows = await db.SettlementReports.AsNoTracking()
            .Where(x => x.LedgerId == ledgerId && x.Status == SettlementReportStatus.Generated)
            .Join(db.Ledgers.AsNoTracking(), report => report.LedgerId, ledger => ledger.Id,
                (report, ledger) => new { report, ledger.Name })
            .Join(db.LedgerMemberships.AsNoTracking(), x => new { x.report.LedgerId, Id = x.report.GeneratedByMembershipId },
                membership => new { membership.LedgerId, Id = membership.Id },
                (x, membership) => new { x.report, x.Name, membership.UserId })
            .Join(db.UserAccounts.AsNoTracking(), x => x.UserId, user => user.Id,
                (x, user) => new
                {
                    x.report.Id,
                    x.report.LedgerId,
                    x.Name,
                    GeneratorName = user.Username,
                    x.report.GeneratedAtUtc,
                    x.report.TotalAmountCents
                })
            .ToListAsync(cancellationToken);

        var reportIds = reportRows.Select(x => x.Id).ToArray();
        var entryCounts = await db.SettlementReportEntries.AsNoTracking()
            .Where(x => x.LedgerId == ledgerId && reportIds.Contains(x.ReportId))
            .GroupBy(x => x.ReportId)
            .Select(x => new { ReportId = x.Key, Count = x.Count() })
            .ToListAsync(cancellationToken);
        var entryCountByReportId = entryCounts.ToDictionary(x => x.ReportId, x => x.Count);

        var reports = reportRows
            .OrderByDescending(x => x.GeneratedAtUtc)
            .Select(x => new SettlementReportSummaryResponse(
                x.Id,
                x.LedgerId,
                x.Name,
                x.GeneratorName,
                ToOffset(x.GeneratedAtUtc),
                entryCountByReportId.GetValueOrDefault(x.Id),
                CentsToAmount(x.TotalAmountCents)))
            .ToList();

        return LedgerServiceResult<IReadOnlyList<SettlementReportSummaryResponse>>.Success(reports);
    }

    public async Task<LedgerServiceResult<SettlementReportResponse>> GetReportAsync(
        Guid ledgerId,
        Guid reportId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (await GetLedgerAccessAsync(ledgerId, userId, cancellationToken) is null)
        {
            return Failure<SettlementReportResponse>("ledger_not_found", "账本不存在或无权访问");
        }

        var report = await db.SettlementReports.AsNoTracking()
            .Where(x => x.LedgerId == ledgerId && x.Id == reportId && x.Status == SettlementReportStatus.Generated)
            .Join(db.Ledgers.AsNoTracking(), x => x.LedgerId, x => x.Id,
                (report, ledger) => new { report, ledger.Name })
            .Join(db.LedgerMemberships.AsNoTracking(), x => new { x.report.LedgerId, Id = x.report.GeneratedByMembershipId },
                membership => new { membership.LedgerId, Id = membership.Id },
                (x, membership) => new { x.report, x.Name, membership.UserId })
            .Join(db.UserAccounts.AsNoTracking(), x => x.UserId, user => user.Id,
                (x, user) => new { x.report, x.Name, GeneratorName = user.Username })
            .SingleOrDefaultAsync(cancellationToken);
        if (report is null)
        {
            return Failure<SettlementReportResponse>("report_not_found", "结算报告不存在");
        }

        var lines = await db.SettlementLines.AsNoTracking()
            .Where(x => x.LedgerId == ledgerId && x.ReportId == reportId)
            .OrderByDescending(x => x.NetAmountCents)
            .ThenBy(x => x.MembershipId)
            .ToListAsync(cancellationToken);
        var transfers = await db.SettlementTransfers.AsNoTracking()
            .Where(x => x.LedgerId == ledgerId && x.ReportId == reportId)
            .OrderByDescending(x => x.AmountCents)
            .ThenBy(x => x.DebtorMembershipId)
            .ToListAsync(cancellationToken);
        var reportEntryRows = await db.SettlementReportEntries.AsNoTracking()
            .Where(x => x.LedgerId == ledgerId && x.ReportId == reportId)
            .Join(db.ExpenseEntries.AsNoTracking(), x => new { x.LedgerId, Id = x.EntryId },
                entry => new { entry.LedgerId, Id = entry.Id },
                (item, entry) => new
                {
                    entry.Id,
                    entry.Purpose,
                    entry.OccurredAtUtc,
                    item.AmountCents,
                    item.EntryVersionAtSettlement
                })
            .OrderByDescending(x => x.OccurredAtUtc)
            .ToListAsync(cancellationToken);
        var reportEntries = reportEntryRows.Select(x => new SettlementEntryResponse(
            x.Id,
            x.Purpose,
            ToOffset(x.OccurredAtUtc),
            CentsToAmount(x.AmountCents),
            x.EntryVersionAtSettlement)).ToArray();
        var membershipIds = lines.Select(x => x.MembershipId)
            .Concat(transfers.SelectMany(x => new[] { x.DebtorMembershipId, x.CreditorMembershipId }))
            .Distinct().ToArray();
        var names = await GetMembershipNamesAsync(ledgerId, membershipIds, cancellationToken);

        return LedgerServiceResult<SettlementReportResponse>.Success(new SettlementReportResponse(
            report.report.Id,
            report.report.LedgerId,
            report.Name,
            report.GeneratorName,
            ToOffset(report.report.GeneratedAtUtc),
            reportEntries.Length,
            CentsToAmount(report.report.TotalAmountCents),
            lines.Select(x => new SettlementLineResponse(
                x.MembershipId, x.DisplayName, CentsToAmount(x.ShareTotalCents), CentsToAmount(x.NetAmountCents))).ToArray(),
            transfers.Select(x => new SettlementTransferResponse(
                x.DebtorMembershipId, names.GetValueOrDefault(x.DebtorMembershipId, "已退出成员"),
                x.CreditorMembershipId, names.GetValueOrDefault(x.CreditorMembershipId, "已退出成员"),
                CentsToAmount(x.AmountCents))).ToArray(),
            reportEntries));
    }

    public async Task<LedgerServiceResult<CreateSettlementResponse>> CreateAsync(
        Guid ledgerId,
        Guid userId,
        string idempotencyKey,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Trim().Length > 64)
        {
            return Failure<CreateSettlementResponse>("validation_failed", "Idempotency-Key 必须为 1 至 64 个字符");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var ledgerExists = await db.Ledgers.AnyAsync(x => x.Id == ledgerId, cancellationToken);
        if (!ledgerExists)
        {
            return Failure<CreateSettlementResponse>("ledger_not_found", "账本不存在");
        }

        await ledgerWriteLock.AcquireAsync(ledgerId, cancellationToken);
        var access = await GetLedgerAccessAsync(ledgerId, userId, cancellationToken);
        if (access is null)
        {
            return Failure<CreateSettlementResponse>("ledger_not_found", "账本不存在或无权访问");
        }

        if (!CanSettle(access.Membership.Role))
        {
            return Failure<CreateSettlementResponse>("forbidden", "只有管理员及所有者可以发起结算");
        }

        var normalizedKey = idempotencyKey.Trim();
        var existingReport = await db.SettlementReports.AsNoTracking()
            .AnyAsync(x => x.LedgerId == ledgerId && x.IdempotencyKey == normalizedKey, cancellationToken);
        if (existingReport)
        {
            var existing = await db.SettlementReports.AsNoTracking()
                .SingleAsync(x => x.LedgerId == ledgerId && x.IdempotencyKey == normalizedKey, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            var existingResponse = await GetReportAsync(ledgerId, existing.Id, userId, cancellationToken);
            if (!existingResponse.Succeeded || existingResponse.Value is null)
            {
                return Failure<CreateSettlementResponse>("report_not_found", "重复请求对应的结算报告不可用");
            }

            return LedgerServiceResult<CreateSettlementResponse>.Success(
                new CreateSettlementResponse(existingResponse.Value, true));
        }

        if (access.Ledger.Status != LedgerStatus.Active)
        {
            return Failure<CreateSettlementResponse>("ledger_not_writable", "当前账本状态不允许结算");
        }

        var snapshot = await BuildSnapshotAsync(ledgerId, cancellationToken);
        if (snapshot.Error is not null)
        {
            return Failure<CreateSettlementResponse>("invalid_settlement_data", snapshot.Error);
        }

        if (snapshot.Entries.Count == 0)
        {
            return Failure<CreateSettlementResponse>("no_unsettled_entries", "当前账本没有可结算账目");
        }

        var now = DateTime.UtcNow;
        var report = new SettlementReport
        {
            LedgerId = ledgerId,
            GeneratedByMembershipId = access.Membership.Id,
            IdempotencyKey = normalizedKey,
            GeneratedAtUtc = now,
            TotalAmountCents = snapshot.TotalCents,
            Status = SettlementReportStatus.Generated
        };
        db.SettlementReports.Add(report);
        db.SettlementReportEntries.AddRange(snapshot.SourceEntries.Select(entry => new SettlementReportEntry
        {
            LedgerId = ledgerId,
            ReportId = report.Id,
            EntryId = entry.Id,
            AmountCents = ToCents(entry.Amount),
            EntryVersionAtSettlement = entry.Version
        }));

        var lineEntities = snapshot.Lines.Select(line => new SettlementLine
        {
            LedgerId = ledgerId,
            ReportId = report.Id,
            MembershipId = line.MembershipId,
            DisplayName = line.DisplayName,
            ShareTotalCents = ToCents(line.ShareTotal),
            NetAmountCents = ToCents(line.NetAmount),
            Currency = "CNY"
        }).ToArray();
        db.SettlementLines.AddRange(lineEntities);
        db.SettlementTransfers.AddRange(snapshot.Transfers.Select(transfer => new SettlementTransfer
        {
            LedgerId = ledgerId,
            ReportId = report.Id,
            DebtorMembershipId = transfer.DebtorMembershipId,
            CreditorMembershipId = transfer.CreditorMembershipId,
            AmountCents = ToCents(transfer.Amount),
            Currency = "CNY",
            CreatedAtUtc = now
        }));

        foreach (var entry in snapshot.SourceEntries)
        {
            entry.Status = EntryStatus.Settled;
            entry.Version++;
            entry.LastModifiedAtUtc = now;
        }

        db.AuditLogs.Add(new AuditLog
        {
            LedgerId = ledgerId,
            ActorUserId = userId,
            Action = LedgerActionType.Settle,
            TargetType = "SettlementReport",
            TargetId = report.Id,
            Result = OperationResult.Succeeded,
            RequestId = NormalizeRequestId(metadata.RequestId),
            Details = JsonSerializer.Serialize(new
            {
                report.Id,
                EntryCount = snapshot.Entries.Count,
                report.TotalAmountCents,
                IdempotencyKey = normalizedKey
            }),
            CreatedAtUtc = now
        });

        var activeMemberUserIds = await db.LedgerMemberships.AsNoTracking()
            .Where(x => x.LedgerId == ledgerId && x.Status == MembershipStatus.Active)
            .Select(x => x.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);
        db.Notifications.AddRange(activeMemberUserIds.Select(recipientUserId => new Notification
        {
            RecipientUserId = recipientUserId,
            LedgerId = ledgerId,
            Type = NotificationType.SettlementGenerated,
            Content = $"账本“{access.Ledger.Name}”已生成结算报告，包含 {snapshot.Entries.Count} 笔账目。",
            CreatedAtUtc = now
        }));

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var createdResponse = await GetReportAsync(ledgerId, report.Id, userId, cancellationToken);
        if (!createdResponse.Succeeded || createdResponse.Value is null)
        {
            return Failure<CreateSettlementResponse>("report_not_found", "结算报告已生成但读取失败");
        }

        return LedgerServiceResult<CreateSettlementResponse>.Success(
            new CreateSettlementResponse(createdResponse.Value, false));
    }

    private async Task<SettlementSnapshot> BuildSnapshotAsync(Guid ledgerId, CancellationToken cancellationToken)
    {
        var entries = await db.ExpenseEntries
            .Where(x => x.LedgerId == ledgerId && x.Status == EntryStatus.Active)
            .OrderBy(x => x.OccurredAtUtc)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
        if (entries.Count == 0)
        {
            return SettlementSnapshot.Empty;
        }

        var entryIds = entries.Select(x => x.Id).ToArray();
        var payments = await db.ExpensePayments.AsNoTracking()
            .Where(x => x.LedgerId == ledgerId && entryIds.Contains(x.EntryId))
            .ToListAsync(cancellationToken);
        var plans = await db.ExpenseSplitPlans.AsNoTracking()
            .Where(x => x.LedgerId == ledgerId && entryIds.Contains(x.EntryId))
            .ToListAsync(cancellationToken);
        var planIds = plans.Select(x => x.Id).ToArray();
        var shares = await db.SplitShares.AsNoTracking()
            .Where(x => x.LedgerId == ledgerId && planIds.Contains(x.SplitPlanId))
            .ToListAsync(cancellationToken);

        var paymentsByEntry = payments.GroupBy(x => x.EntryId).ToDictionary(x => x.Key, x => x.ToArray());
        var plansByEntry = plans.ToDictionary(x => x.EntryId);
        var sharesByPlan = shares.GroupBy(x => x.SplitPlanId).ToDictionary(x => x.Key, x => x.ToArray());
        var netByMembership = new Dictionary<Guid, (long Paid, long Share)>();
        long totalCents = 0;

        foreach (var entry in entries)
        {
            var amountCents = ToCents(entry.Amount);
            if (!paymentsByEntry.TryGetValue(entry.Id, out var entryPayments)
                || entryPayments.Length == 0
                || !plansByEntry.TryGetValue(entry.Id, out var plan)
                || !sharesByPlan.TryGetValue(plan.Id, out var entryShares)
                || entryShares.Length == 0)
            {
                return SettlementSnapshot.Invalid("有账目缺少完整的付款或分摊快照，已中止结算");
            }

            var paymentCents = entryPayments.Sum(x => ToCents(x.Amount));
            var shareCents = entryShares.Sum(x => x.AmountCents);
            if (paymentCents != amountCents || shareCents != amountCents
                || plan.TotalCents != amountCents)
            {
                return SettlementSnapshot.Invalid("账目的付款或分摊快照与账目金额不一致，已中止结算");
            }

            foreach (var payment in entryPayments)
            {
                var current = netByMembership.GetValueOrDefault(payment.PayerMembershipId);
                netByMembership[payment.PayerMembershipId] = (checked(current.Paid + ToCents(payment.Amount)), current.Share);
            }

            foreach (var share in entryShares)
            {
                var current = netByMembership.GetValueOrDefault(share.MembershipId);
                netByMembership[share.MembershipId] = (current.Paid, checked(current.Share + share.AmountCents));
            }

            totalCents = checked(totalCents + amountCents);
        }

        if (netByMembership.Values.Sum(x => x.Paid - x.Share) != 0)
        {
            return SettlementSnapshot.Invalid("账本成员净额合计不为零，已中止结算");
        }

        var membershipIds = netByMembership.Keys.ToArray();
        var names = await GetMembershipNamesAsync(ledgerId, membershipIds, cancellationToken);
        if (names.Count != membershipIds.Length)
        {
            return SettlementSnapshot.Invalid("付款或分摊快照引用了不存在的历史成员，已中止结算");
        }

        var lines = netByMembership.Select(pair => new SettlementLineResponse(
                pair.Key,
                names[pair.Key],
                CentsToAmount(pair.Value.Share),
                CentsToAmount(pair.Value.Paid - pair.Value.Share)))
            .OrderByDescending(x => x.NetAmount)
            .ThenBy(x => x.MembershipId)
            .ToArray();
        var creditors = lines.Where(x => x.NetAmount > 0)
            .OrderByDescending(x => x.NetAmount)
            .ThenBy(x => x.MembershipId)
            .Select(x => new SettlementBalance(x.MembershipId, x.DisplayName, ToCents(x.NetAmount)))
            .ToArray();
        var debtors = lines.Where(x => x.NetAmount < 0)
            .OrderByDescending(x => Math.Abs(ToCents(x.NetAmount)))
            .ThenBy(x => x.MembershipId)
            .Select(x => new SettlementBalance(x.MembershipId, x.DisplayName, Math.Abs(ToCents(x.NetAmount))))
            .ToArray();
        var transfers = MatchTransfers(debtors, creditors);
        var entryResponses = entries.Select(x => new SettlementEntryResponse(
            x.Id, x.Purpose, ToOffset(x.OccurredAtUtc), x.Amount, x.Version)).ToArray();

        return new SettlementSnapshot(entries, entryResponses, lines, transfers, totalCents, null);
    }

    private async Task<Dictionary<Guid, string>> GetMembershipNamesAsync(
        Guid ledgerId,
        Guid[] membershipIds,
        CancellationToken cancellationToken)
    {
        if (membershipIds.Length == 0) return [];

        var rows = await db.LedgerMemberships.AsNoTracking()
            .Where(x => x.LedgerId == ledgerId && membershipIds.Contains(x.Id))
            .Join(db.UserAccounts.AsNoTracking(), x => x.UserId, x => x.Id,
                (membership, user) => new { membership.Id, membership.Remark, user.Username })
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(
            x => x.Id,
            x => string.IsNullOrWhiteSpace(x.Remark) ? x.Username : x.Remark!);
    }

    private async Task<LedgerAccess?> GetLedgerAccessAsync(
        Guid ledgerId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var membership = await db.LedgerMemberships.AsNoTracking()
            .SingleOrDefaultAsync(x => x.LedgerId == ledgerId
                && x.UserId == userId
                && x.Status == MembershipStatus.Active, cancellationToken);
        if (membership is null) return null;

        var ledger = await db.Ledgers.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == ledgerId
                && (x.Status == LedgerStatus.Active || x.Status == LedgerStatus.Archived), cancellationToken);
        return ledger is null ? null : new LedgerAccess(membership, ledger);
    }

    private static IReadOnlyList<SettlementTransferResponse> MatchTransfers(
        SettlementBalance[] debtors,
        SettlementBalance[] creditors)
    {
        var result = new List<SettlementTransferResponse>();
        var debtorIndex = 0;
        var creditorIndex = 0;
        while (debtorIndex < debtors.Length && creditorIndex < creditors.Length)
        {
            var amount = Math.Min(debtors[debtorIndex].RemainingCents, creditors[creditorIndex].RemainingCents);
            if (amount <= 0) throw new InvalidOperationException("Settlement matching produced a non-positive transfer.");

            result.Add(new SettlementTransferResponse(
                debtors[debtorIndex].MembershipId,
                debtors[debtorIndex].DisplayName,
                creditors[creditorIndex].MembershipId,
                creditors[creditorIndex].DisplayName,
                CentsToAmount(amount)));
            debtors[debtorIndex].RemainingCents -= amount;
            creditors[creditorIndex].RemainingCents -= amount;
            if (debtors[debtorIndex].RemainingCents == 0) debtorIndex++;
            if (creditors[creditorIndex].RemainingCents == 0) creditorIndex++;
        }

        if (debtorIndex != debtors.Length || creditorIndex != creditors.Length)
        {
            throw new InvalidOperationException("Settlement transfers do not balance the member net amounts.");
        }

        return result;
    }

    private static bool CanSettle(LedgerRole role) => role is LedgerRole.Owner or LedgerRole.Admin;

    private static long ToCents(decimal amount)
    {
        if (decimal.Round(amount, 2) != amount)
        {
            throw new InvalidOperationException("Settlement amounts must be precise to cents.");
        }

        return decimal.ToInt64(amount * 100m);
    }

    private static decimal CentsToAmount(long cents) => cents / 100m;

    private static DateTimeOffset ToOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static string NormalizeRequestId(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return Guid.NewGuid().ToString("N");
        var normalized = value.Trim();
        return normalized.Length <= 64 ? normalized : normalized[..64];
    }

    private static LedgerServiceResult<T> Failure<T>(string code, string message) =>
        LedgerServiceResult<T>.Failure(code, message);

    private sealed record LedgerAccess(LedgerMembership Membership, Ledger Ledger);

    private sealed record SettlementSnapshot(
        IReadOnlyList<ExpenseEntry> SourceEntries,
        IReadOnlyList<SettlementEntryResponse> Entries,
        IReadOnlyList<SettlementLineResponse> Lines,
        IReadOnlyList<SettlementTransferResponse> Transfers,
        long TotalCents,
        string? Error)
    {
        public static SettlementSnapshot Empty { get; } = new([], [], [], [], 0, null);
        public static SettlementSnapshot Invalid(string error) => new([], [], [], [], 0, error);
    }

    private sealed class SettlementBalance(Guid membershipId, string displayName, long remainingCents)
    {
        public Guid MembershipId { get; } = membershipId;
        public string DisplayName { get; } = displayName;
        public long RemainingCents { get; set; } = remainingCents;
    }
}
