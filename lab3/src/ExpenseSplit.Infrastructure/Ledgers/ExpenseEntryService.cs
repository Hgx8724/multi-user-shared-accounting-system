using System.Text.Json;
using ExpenseSplit.Application.Authentication;
using ExpenseSplit.Application.Ledgers;
using ExpenseSplit.Contracts.Ledgers;
using ExpenseSplit.Domain.Auditing;
using ExpenseSplit.Domain.Common;
using ExpenseSplit.Domain.Expenses;
using ExpenseSplit.Domain.Identity;
using ExpenseSplit.Domain.Ledgers;
using ExpenseSplit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ExpenseSplit.Infrastructure.Ledgers;

public sealed class ExpenseEntryService(
    ExpenseSplitDbContext db,
    ILedgerWriteLock ledgerWriteLock) : IExpenseEntryService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<LedgerServiceResult<IReadOnlyList<ExpenseEntryResponse>>> ListAsync(
        Guid ledgerId,
        Guid actorUserId,
        string? status,
        string? category,
        Guid? payerMembershipId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default)
    {
        if (!await CanReadAsync(ledgerId, actorUserId, cancellationToken))
        {
            return Failure<IReadOnlyList<ExpenseEntryResponse>>("ledger_not_found", "账本不存在或无权访问");
        }

        var query = db.ExpenseEntries.AsNoTracking().Where(x => x.LedgerId == ledgerId);
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<EntryStatus>(status, true, out var parsedStatus) || !Enum.IsDefined(parsedStatus))
            {
                return Failure<IReadOnlyList<ExpenseEntryResponse>>("validation_failed", "无效的账目状态");
            }

            query = query.Where(x => x.Status == parsedStatus);
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            if (!Enum.TryParse<PresetCategory>(category, true, out var parsedCategory) || !Enum.IsDefined(parsedCategory))
            {
                return Failure<IReadOnlyList<ExpenseEntryResponse>>("validation_failed", "无效的账目类别");
            }

            query = query.Where(x => x.Category == parsedCategory);
        }

        if (from is not null && to is not null && from >= to)
        {
            return Failure<IReadOnlyList<ExpenseEntryResponse>>("validation_failed", "起始时间必须早于结束时间");
        }

        if (from is not null) query = query.Where(x => x.OccurredAtUtc >= from.Value.UtcDateTime);
        if (to is not null) query = query.Where(x => x.OccurredAtUtc < to.Value.UtcDateTime);
        if (payerMembershipId is not null)
        {
            var matchingEntryIds = db.ExpensePayments.AsNoTracking()
                .Where(x => x.LedgerId == ledgerId && x.PayerMembershipId == payerMembershipId)
                .Select(x => x.EntryId);
            query = query.Where(x => matchingEntryIds.Contains(x.Id));
        }

        var entries = await query.OrderByDescending(x => x.OccurredAtUtc)
            .ThenByDescending(x => x.CreatedAtUtc)
            .Take(500)
            .ToListAsync(cancellationToken);
        return LedgerServiceResult<IReadOnlyList<ExpenseEntryResponse>>.Success(
            await MapEntriesAsync(ledgerId, entries, cancellationToken));
    }

    public async Task<LedgerServiceResult<ExpenseEntryResponse>> GetAsync(
        Guid ledgerId,
        Guid entryId,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await CanReadAsync(ledgerId, actorUserId, cancellationToken))
        {
            return Failure<ExpenseEntryResponse>("ledger_not_found", "账本不存在或无权访问");
        }

        var entry = await db.ExpenseEntries.AsNoTracking()
            .SingleOrDefaultAsync(x => x.LedgerId == ledgerId && x.Id == entryId, cancellationToken);
        if (entry is null) return Failure<ExpenseEntryResponse>("entry_not_found", "账目不存在");

        var mapped = await MapEntriesAsync(ledgerId, [entry], cancellationToken);
        return LedgerServiceResult<ExpenseEntryResponse>.Success(mapped[0]);
    }

    public async Task<LedgerServiceResult<ExpenseEntryResponse>> SaveAsync(
        Guid ledgerId,
        Guid? entryId,
        Guid actorUserId,
        SaveExpenseEntryRequest request,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default)
    {
        var validation = ValidateRequest(request);
        if (validation is not null) return Failure<ExpenseEntryResponse>("validation_failed", validation);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await LockActiveLedgerAsync(ledgerId, cancellationToken))
        {
            return Failure<ExpenseEntryResponse>("ledger_not_found", "账本不存在或当前不可写");
        }

        var membership = await GetMembershipAsync(ledgerId, actorUserId, cancellationToken);
        if (membership is null || membership.Role == LedgerRole.Viewer)
        {
            return Failure<ExpenseEntryResponse>("forbidden", "当前角色无权新增或修改账目");
        }

        var participantRows = await db.LedgerMemberships
            .Where(x => x.LedgerId == ledgerId
                && request.ParticipantMembershipIds.Contains(x.Id)
                && x.Status == MembershipStatus.Active
                && x.Role != LedgerRole.Viewer)
            .Select(x => new ExpenseEntryParticipant(x.Id, x.UserId))
            .ToListAsync(cancellationToken);
        if (participantRows.Count != request.ParticipantMembershipIds.Distinct().Count())
        {
            return Failure<ExpenseEntryResponse>("validation_failed", "分摊成员必须是当前账本中的有效非访客成员");
        }

        var splitMethod = Enum.Parse<SplitMethod>(request.SplitMethod, true);
        var category = Enum.Parse<PresetCategory>(request.Category, true);
        var actorIsManager = membership.Role is LedgerRole.Owner or LedgerRole.Admin;
        ExpenseEntry? entry = null;
        ApprovalRequest? pending = null;
        var now = DateTime.UtcNow;

        if (entryId is null)
        {
            entry = new ExpenseEntry
            {
                LedgerId = ledgerId,
                CreatorMembershipId = membership.Id,
                Purpose = request.Purpose.Trim(),
                OccurredAtUtc = request.OccurredAtUtc.UtcDateTime,
                Category = category,
                Amount = request.Amount,
                Remark = NormalizeRemark(request.Remark),
                Status = actorIsManager ? EntryStatus.Active : EntryStatus.Pending,
                CreatedAtUtc = now,
                LastModifiedAtUtc = now,
                Version = 1
            };
            db.ExpenseEntries.Add(entry);
            if (actorIsManager)
            {
                await SaveBreakdownAsync(ledgerId, entry, membership.Id, request, splitMethod, participantRows, now, cancellationToken);
            }
            else
            {
                pending = new ApprovalRequest
                {
                    LedgerId = ledgerId,
                    EntryId = entry.Id,
                    ApplicantMembershipId = membership.Id,
                    RequestType = ApprovalRequestType.CreateEntry,
                    PayloadSnapshot = JsonSerializer.Serialize(request, JsonOptions),
                    Status = ApprovalStatus.Pending,
                    SubmittedAtUtc = now,
                    Version = 1
                };
                db.ApprovalRequests.Add(pending);
            }

            AddAudit(ledgerId, actorUserId,
                actorIsManager ? LedgerActionType.Create : LedgerActionType.Submit,
                "ExpenseEntry", entry.Id, new { entry.Purpose, entry.Amount, entry.Category, entry.Status }, metadata, now);
        }
        else
        {
            entry = await db.ExpenseEntries.SingleOrDefaultAsync(
                x => x.LedgerId == ledgerId && x.Id == entryId.Value,
                cancellationToken);
            if (entry is null) return Failure<ExpenseEntryResponse>("entry_not_found", "账目不存在");
            if (entry.Status is EntryStatus.Settled or EntryStatus.Revoked or EntryStatus.Rejected or EntryStatus.Draft)
            {
                return Failure<ExpenseEntryResponse>("invalid_state", "当前账目状态不允许修改");
            }
            if (entry.Status == EntryStatus.Pending
                || await db.ApprovalRequests.AnyAsync(x => x.LedgerId == ledgerId
                    && x.EntryId == entry.Id
                    && x.Status == ApprovalStatus.Pending
                    && x.RequestType == ApprovalRequestType.UpdateEntry, cancellationToken))
            {
                return Failure<ExpenseEntryResponse>("approval_pending", "该账目已有待审核申请");
            }

            if (!actorIsManager)
            {
                pending = new ApprovalRequest
                {
                    LedgerId = ledgerId,
                    EntryId = entry.Id,
                    ApplicantMembershipId = membership.Id,
                    RequestType = ApprovalRequestType.UpdateEntry,
                    PayloadSnapshot = JsonSerializer.Serialize(request, JsonOptions),
                    Status = ApprovalStatus.Pending,
                    SubmittedAtUtc = now,
                    Version = 1
                };
                db.ApprovalRequests.Add(pending);
                AddAudit(ledgerId, actorUserId, LedgerActionType.Submit, "ExpenseEntry", entry.Id,
                    new { requestType = "UpdateEntry", entry.Version }, metadata, now);
            }
            else
            {
                var before = CreateEntrySnapshot(entry);
                ApplyEntryFields(entry, request, now);
                await SaveBreakdownAsync(ledgerId, entry, entry.CreatorMembershipId, request, splitMethod,
                    participantRows, now, cancellationToken, preserveExistingPayer: true);
                AddChangeRecord(entry, actorUserId, before, request, now);
                if (entry.CreatorMembershipId != membership.Id)
                {
                    var creator = await db.LedgerMemberships.SingleAsync(
                        x => x.LedgerId == ledgerId && x.Id == entry.CreatorMembershipId, cancellationToken);
                    db.Notifications.Add(new Notification
                    {
                        RecipientUserId = creator.UserId,
                        LedgerId = ledgerId,
                        EntryId = entry.Id,
                        Type = NotificationType.EntryModified,
                        Content = $"账目“{entry.Purpose}”已由管理员修改。",
                        CreatedAtUtc = now
                    });
                }

                AddAudit(ledgerId, actorUserId, LedgerActionType.Update, "ExpenseEntry", entry.Id,
                    new { entry.Version, entry.Purpose, entry.Amount }, metadata, now);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        var response = await GetAsync(ledgerId, entry!.Id, actorUserId, cancellationToken);
        return response;
    }

    public async Task<LedgerServiceResult<bool>> WithdrawAsync(
        Guid ledgerId,
        Guid entryId,
        Guid actorUserId,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await LockActiveLedgerAsync(ledgerId, cancellationToken))
        {
            return Failure<bool>("ledger_not_found", "账本不存在或当前不可写");
        }

        var membership = await GetMembershipAsync(ledgerId, actorUserId, cancellationToken);
        var approval = await db.ApprovalRequests
            .OrderByDescending(x => x.SubmittedAtUtc)
            .FirstOrDefaultAsync(x => x.LedgerId == ledgerId
                && x.EntryId == entryId
                && x.Status == ApprovalStatus.Pending,
                cancellationToken);
        if (membership is null || approval is null || approval.ApplicantMembershipId != membership.Id)
        {
            return Failure<bool>("forbidden", "只能撤回自己尚未处理的申请");
        }

        var entry = await db.ExpenseEntries.SingleAsync(x => x.LedgerId == ledgerId && x.Id == entryId, cancellationToken);
        approval.Status = ApprovalStatus.Withdrawn;
        approval.ReviewedAtUtc = DateTime.UtcNow;
        approval.Version++;
        if (approval.RequestType == ApprovalRequestType.CreateEntry)
        {
            entry.Status = EntryStatus.Revoked;
            entry.Version++;
            entry.LastModifiedAtUtc = DateTime.UtcNow;
        }

        AddAudit(ledgerId, actorUserId, LedgerActionType.Withdraw, "ApprovalRequest", approval.Id,
            new { entryId }, metadata, DateTime.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return LedgerServiceResult<bool>.Success(true);
    }

    public async Task<LedgerServiceResult<IReadOnlyList<ExpenseApprovalResponse>>> ListApprovalsAsync(
        Guid ledgerId,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (!await CanReadAsync(ledgerId, actorUserId, cancellationToken))
        {
            return Failure<IReadOnlyList<ExpenseApprovalResponse>>("ledger_not_found", "账本不存在或无权访问");
        }

        var membership = await GetMembershipAsync(ledgerId, actorUserId, cancellationToken);
        if (membership is null || membership.Role is not (LedgerRole.Owner or LedgerRole.Admin))
        {
            return Failure<IReadOnlyList<ExpenseApprovalResponse>>("forbidden", "只有管理员及所有者可以查看待审批申请");
        }

        var requests = await db.ApprovalRequests.AsNoTracking()
            .Where(x => x.LedgerId == ledgerId
                && x.Status == ApprovalStatus.Pending
                && (x.RequestType == ApprovalRequestType.CreateEntry || x.RequestType == ApprovalRequestType.UpdateEntry))
            .OrderBy(x => x.SubmittedAtUtc)
            .ToListAsync(cancellationToken);
        var applicantIds = requests.Select(x => x.ApplicantMembershipId).Distinct().ToArray();
        var names = await GetDisplayNamesAsync(ledgerId, applicantIds, cancellationToken);
        var results = requests.Select(x => new ExpenseApprovalResponse(
            x.Id,
            x.RequestType.ToString(),
            x.Status.ToString(),
            x.ApplicantMembershipId,
            names.GetValueOrDefault(x.ApplicantMembershipId, "未知成员"),
            ToOffset(x.SubmittedAtUtc),
            x.ReviewRemark,
            JsonSerializer.Deserialize<SaveExpenseEntryRequest>(x.PayloadSnapshot, JsonOptions))).ToArray();
        return LedgerServiceResult<IReadOnlyList<ExpenseApprovalResponse>>.Success(results);
    }

    public async Task<LedgerServiceResult<bool>> ReviewAsync(
        Guid ledgerId,
        Guid approvalId,
        Guid actorUserId,
        bool approve,
        string? remark,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default)
    {
        if (remark?.Length > 500) return Failure<bool>("validation_failed", "审核意见不能超过 500 个字符");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await LockActiveLedgerAsync(ledgerId, cancellationToken))
        {
            return Failure<bool>("ledger_not_found", "账本不存在或当前不可写");
        }

        var reviewer = await GetMembershipAsync(ledgerId, actorUserId, cancellationToken);
        if (reviewer is null || reviewer.Role is not (LedgerRole.Owner or LedgerRole.Admin))
        {
            return Failure<bool>("forbidden", "只有管理员及所有者可以审批账目");
        }

        var approval = await db.ApprovalRequests.SingleOrDefaultAsync(x => x.Id == approvalId
            && x.LedgerId == ledgerId
            && x.Status == ApprovalStatus.Pending
            && (x.RequestType == ApprovalRequestType.CreateEntry || x.RequestType == ApprovalRequestType.UpdateEntry), cancellationToken);
        if (approval is null) return Failure<bool>("approval_not_found", "待审批申请不存在或已处理");

        var applicant = await db.LedgerMemberships.SingleAsync(
            x => x.LedgerId == ledgerId && x.Id == approval.ApplicantMembershipId, cancellationToken);
        if (applicant.UserId == actorUserId)
        {
            return Failure<bool>("forbidden", "不能审批自己提交的申请");
        }

        var entry = await db.ExpenseEntries.SingleAsync(
            x => x.LedgerId == ledgerId && x.Id == approval.EntryId, cancellationToken);
        var expectedEntryStatus = approval.RequestType == ApprovalRequestType.CreateEntry
            ? EntryStatus.Pending
            : EntryStatus.Active;
        if (approve && entry.Status != expectedEntryStatus)
        {
            return Failure<bool>("invalid_state", "账目状态已变化，当前申请不能再批准");
        }

        var request = JsonSerializer.Deserialize<SaveExpenseEntryRequest>(approval.PayloadSnapshot, JsonOptions)
            ?? throw new InvalidOperationException("Stored expense approval payload is invalid.");
        var participants = await db.LedgerMemberships
            .Where(x => x.LedgerId == ledgerId
                && request.ParticipantMembershipIds.Contains(x.Id)
                && x.Status == MembershipStatus.Active
                && x.Role != LedgerRole.Viewer)
            .Select(x => new ExpenseEntryParticipant(x.Id, x.UserId))
            .ToListAsync(cancellationToken);
        if (participants.Count != request.ParticipantMembershipIds.Distinct().Count())
        {
            return Failure<bool>("invalid_state", "申请中的分摊成员已不再有效，无法审批");
        }

        var now = DateTime.UtcNow;
        approval.ReviewerMembershipId = reviewer.Id;
        approval.ReviewedAtUtc = now;
        approval.ReviewRemark = NormalizeRemark(remark);
        approval.Status = approve ? ApprovalStatus.Approved : ApprovalStatus.Rejected;
        approval.Version++;
        if (approve)
        {
            var splitMethod = Enum.Parse<SplitMethod>(request.SplitMethod, true);
            if (approval.RequestType == ApprovalRequestType.CreateEntry)
            {
                ApplyEntryFields(entry, request, now);
                entry.Status = EntryStatus.Active;
                await SaveBreakdownAsync(ledgerId, entry, entry.CreatorMembershipId, request, splitMethod,
                    participants, now, cancellationToken);
            }
            else
            {
                var before = CreateEntrySnapshot(entry);
                ApplyEntryFields(entry, request, now);
                await SaveBreakdownAsync(ledgerId, entry, entry.CreatorMembershipId, request, splitMethod,
                    participants, now, cancellationToken, preserveExistingPayer: true);
                AddChangeRecord(entry, actorUserId, before, request, now);
            }
        }
        else if (approval.RequestType == ApprovalRequestType.CreateEntry)
        {
            entry.Status = EntryStatus.Rejected;
            entry.Version++;
            entry.LastModifiedAtUtc = now;
        }

        var creator = await db.LedgerMemberships.SingleAsync(
            x => x.LedgerId == ledgerId && x.Id == entry.CreatorMembershipId, cancellationToken);
        foreach (var recipientUserId in new[] { applicant.UserId, creator.UserId }.Distinct())
        {
            db.Notifications.Add(new Notification
            {
                RecipientUserId = recipientUserId,
                LedgerId = ledgerId,
                EntryId = entry.Id,
                Type = approve ? NotificationType.ApprovalApproved : NotificationType.ApprovalRejected,
                Content = approve
                    ? $"账目“{entry.Purpose}”的申请已通过审核。"
                    : $"账目“{entry.Purpose}”的申请未通过审核。{approval.ReviewRemark}",
                CreatedAtUtc = now
            });
        }
        AddAudit(ledgerId, actorUserId, approve ? LedgerActionType.Approve : LedgerActionType.Reject,
            "ApprovalRequest", approval.Id, new { entryId = entry.Id, approve, approval.ReviewRemark }, metadata, now);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return LedgerServiceResult<bool>.Success(true);
    }

    private async Task<IReadOnlyList<ExpenseEntryResponse>> MapEntriesAsync(
        Guid ledgerId,
        IReadOnlyList<ExpenseEntry> entries,
        CancellationToken cancellationToken)
    {
        if (entries.Count == 0) return [];
        var entryIds = entries.Select(x => x.Id).ToArray();
        var memberships = await db.LedgerMemberships.AsNoTracking()
            .Where(x => x.LedgerId == ledgerId)
            .Join(db.UserAccounts.AsNoTracking(), m => m.UserId, u => u.Id,
                (m, u) => new { m.Id, m.Remark, u.Username })
            .ToDictionaryAsync(x => x.Id, cancellationToken);
        string Name(Guid id) => memberships.TryGetValue(id, out var member)
            ? string.IsNullOrWhiteSpace(member.Remark) ? member.Username : member.Remark
            : "已退出成员";

        var payments = await db.ExpensePayments.AsNoTracking()
            .Where(x => x.LedgerId == ledgerId && entryIds.Contains(x.EntryId))
            .ToListAsync(cancellationToken);
        var plans = await db.ExpenseSplitPlans.AsNoTracking()
            .Where(x => x.LedgerId == ledgerId && entryIds.Contains(x.EntryId))
            .ToDictionaryAsync(x => x.EntryId, cancellationToken);
        var planIds = plans.Values.Select(x => x.Id).ToArray();
        var shares = await db.SplitShares.AsNoTracking()
            .Where(x => x.LedgerId == ledgerId && planIds.Contains(x.SplitPlanId))
            .ToListAsync(cancellationToken);
        var approvals = await db.ApprovalRequests.AsNoTracking()
            .Where(x => x.LedgerId == ledgerId && entryIds.Contains(x.EntryId!.Value))
            .OrderBy(x => x.SubmittedAtUtc)
            .ToListAsync(cancellationToken);
        var approvalApplicantIds = approvals.Select(x => x.ApplicantMembershipId).Distinct().ToArray();
        var applicantNames = approvalApplicantIds.ToDictionary(id => id, Name);
        var changes = await db.ChangeRecords.AsNoTracking()
            .Where(x => x.LedgerId == ledgerId && entryIds.Contains(x.EntryId))
            .OrderBy(x => x.ChangeNo)
            .ToListAsync(cancellationToken);
        var changeOperatorIds = changes.Select(x => x.OperatorUserId).Distinct().ToArray();
        var changeOperatorNames = await db.UserAccounts.AsNoTracking()
            .Where(x => changeOperatorIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.Username, cancellationToken);

        return entries.Select(entry => new ExpenseEntryResponse(
            entry.Id,
            entry.CreatorMembershipId,
            Name(entry.CreatorMembershipId),
            entry.Purpose,
            ToOffset(entry.OccurredAtUtc),
            entry.Category.ToString(),
            entry.Amount,
            entry.Remark,
            entry.Status.ToString(),
            ToOffset(entry.CreatedAtUtc),
            entry.Version,
            payments.Where(x => x.EntryId == entry.Id)
                .Select(x => new ExpensePaymentResponse(x.PayerMembershipId, Name(x.PayerMembershipId), x.Amount)).ToArray(),
            plans.TryGetValue(entry.Id, out var plan) ? plan.StrategyType.ToString() : null,
            plans.TryGetValue(entry.Id, out plan)
                ? shares.Where(x => x.SplitPlanId == plan.Id)
                    .Select(x => new ExpenseShareResponse(x.MembershipId, Name(x.MembershipId), x.AmountCents / 100m)).ToArray()
                : [],
            approvals.Where(x => x.EntryId == entry.Id).Select(x => new ExpenseApprovalResponse(
                x.Id,
                x.RequestType.ToString(),
                x.Status.ToString(),
                x.ApplicantMembershipId,
                applicantNames.GetValueOrDefault(x.ApplicantMembershipId, "未知成员"),
                ToOffset(x.SubmittedAtUtc),
                x.ReviewRemark,
                JsonSerializer.Deserialize<SaveExpenseEntryRequest>(x.PayloadSnapshot, JsonOptions))).ToArray(),
            changes.Where(x => x.EntryId == entry.Id).Select(x => new ExpenseChangeResponse(
                ToOffset(x.ChangedAtUtc),
                changeOperatorNames.GetValueOrDefault(x.OperatorUserId, "已注销用户"),
                x.BeforeSnapshot,
                x.AfterSnapshot)).ToArray())).ToArray();
    }

    private async Task SaveBreakdownAsync(
        Guid ledgerId,
        ExpenseEntry entry,
        Guid payerMembershipId,
        SaveExpenseEntryRequest request,
        SplitMethod splitMethod,
        IReadOnlyList<ExpenseEntryParticipant> participantRows,
        DateTime now,
        CancellationToken cancellationToken,
        bool preserveExistingPayer = false)
    {
        var oldPayments = await db.ExpensePayments
            .Where(x => x.LedgerId == ledgerId && x.EntryId == entry.Id)
            .ToListAsync(cancellationToken);
        var oldPlan = await db.ExpenseSplitPlans.SingleOrDefaultAsync(
            x => x.LedgerId == ledgerId && x.EntryId == entry.Id, cancellationToken);
        if (oldPlan is not null)
        {
            var oldShares = await db.SplitShares
                .Where(x => x.LedgerId == ledgerId && x.SplitPlanId == oldPlan.Id)
                .ToListAsync(cancellationToken);
            db.SplitShares.RemoveRange(oldShares);
            db.ExpenseSplitPlans.Remove(oldPlan);
        }

        Guid actualPayer = payerMembershipId;
        if (preserveExistingPayer && oldPayments.Count > 0) actualPayer = oldPayments[0].PayerMembershipId;
        db.ExpensePayments.RemoveRange(oldPayments);
        db.ExpensePayments.Add(new ExpensePayment
        {
            LedgerId = ledgerId,
            EntryId = entry.Id,
            PayerMembershipId = actualPayer,
            Amount = request.Amount,
            PaidAtUtc = now
        });

        var members = participantRows.Select(x => (x.Id, x.UserId)).ToArray();
        var totalCents = decimal.ToInt64(request.Amount * 100m);
        var shares = new List<(Guid MembershipId, long Cents, int Adjustment)>();
        var ledger = await db.Ledgers.SingleAsync(x => x.Id == ledgerId, cancellationToken);
        var cursorBefore = ledger.RoundingCursor;
        if (splitMethod == SplitMethod.Manual)
        {
            shares.AddRange(request.ManualShares.Select(x =>
                (x.MembershipId, decimal.ToInt64(x.Amount * 100m), 0)));
        }
        else
        {
            var baseShare = totalCents / members.Length;
            var remainder = totalCents % members.Length;
            var startIndex = (int)((ledger.RoundingCursor % members.Length + members.Length) % members.Length);
            for (var index = 0; index < members.Length; index++)
            {
                var distance = (index - startIndex + members.Length) % members.Length;
                var adjustment = distance < remainder ? 1 : 0;
                shares.Add((members[index].Id, baseShare + adjustment, adjustment));
            }

            ledger.RoundingCursor = (ledger.RoundingCursor + remainder) % members.Length;
            ledger.Version++;
            ledger.UpdatedAtUtc = now;
        }

        var plan = new ExpenseSplitPlan
        {
            LedgerId = ledgerId,
            EntryId = entry.Id,
            StrategyType = splitMethod,
            ParticipantCount = shares.Count,
            TotalCents = totalCents,
            RoundingCursorBefore = cursorBefore,
            RoundingCursorAfter = ledger.RoundingCursor,
            CreatedAtUtc = now
        };
        db.ExpenseSplitPlans.Add(plan);
        db.SplitShares.AddRange(shares.Select(x => new SplitShare
        {
            LedgerId = ledgerId,
            SplitPlanId = plan.Id,
            MembershipId = x.MembershipId,
            AmountCents = x.Cents,
            RoundingAdjustmentCents = x.Adjustment
        }));
    }

    private async Task<bool> CanReadAsync(Guid ledgerId, Guid actorUserId, CancellationToken cancellationToken)
    {
        var role = await db.LedgerMemberships
            .AsNoTracking()
            .Where(x => x.LedgerId == ledgerId
                && x.UserId == actorUserId
                && x.Status == MembershipStatus.Active)
            .Select(x => (LedgerRole?)x.Role)
            .SingleOrDefaultAsync(cancellationToken);
        if (role is null) return false;

        var status = await db.Ledgers.AsNoTracking()
            .Where(x => x.Id == ledgerId)
            .Select(x => (LedgerStatus?)x.Status)
            .SingleOrDefaultAsync(cancellationToken);
        return status is LedgerStatus.Active or LedgerStatus.Archived
            || (status == LedgerStatus.PendingDeletion && role == LedgerRole.Owner);
    }

    private async Task<bool> LockActiveLedgerAsync(Guid ledgerId, CancellationToken cancellationToken)
    {
        if (!await db.Ledgers.AnyAsync(x => x.Id == ledgerId && x.Status == LedgerStatus.Active, cancellationToken))
            return false;
        await ledgerWriteLock.AcquireAsync(ledgerId, cancellationToken);
        return await db.Ledgers.AnyAsync(x => x.Id == ledgerId && x.Status == LedgerStatus.Active, cancellationToken);
    }

    private Task<LedgerMembership?> GetMembershipAsync(Guid ledgerId, Guid userId, CancellationToken cancellationToken) =>
        db.LedgerMemberships.SingleOrDefaultAsync(x => x.LedgerId == ledgerId
            && x.UserId == userId && x.Status == MembershipStatus.Active, cancellationToken);

    private async Task<Dictionary<Guid, string>> GetDisplayNamesAsync(
        Guid ledgerId,
        Guid[] membershipIds,
        CancellationToken cancellationToken)
    {
        var rows = await db.LedgerMemberships.AsNoTracking()
            .Where(x => x.LedgerId == ledgerId && membershipIds.Contains(x.Id))
            .Join(db.UserAccounts.AsNoTracking(), m => m.UserId, u => u.Id,
                (m, u) => new { m.Id, m.Remark, u.Username })
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(x => x.Id, x => string.IsNullOrWhiteSpace(x.Remark) ? x.Username : x.Remark!);
    }

    private static string? ValidateRequest(SaveExpenseEntryRequest request)
    {
        if (request.ParticipantMembershipIds is null || request.ManualShares is null)
            return "必须提供分摊成员和分摊金额列表";
        if (string.IsNullOrWhiteSpace(request.Purpose) || request.Purpose.Trim().Length > 200)
            return "用途必须为 1 至 200 个字符";
        if (request.Amount < 0.01m || request.Amount > 92233720368547758.07m
            || decimal.Round(request.Amount, 2) != request.Amount)
            return "金额必须至少为 0.01 元、精确到分且不能超过系统支持上限";
        if (request.OccurredAtUtc == default)
            return "请填写有效的发生时间";
        if (!Enum.TryParse<PresetCategory>(request.Category, true, out var category) || !Enum.IsDefined(category))
            return "请选择有效的账目类别";
        if (!Enum.TryParse<SplitMethod>(request.SplitMethod, true, out var splitMethod) || !Enum.IsDefined(splitMethod))
            return "请选择有效的分摊方式";
        if (request.ParticipantMembershipIds.Count == 0
            || request.ParticipantMembershipIds.Any(x => x == Guid.Empty)
            || request.ParticipantMembershipIds.Distinct().Count() != request.ParticipantMembershipIds.Count)
            return "请选择至少一位不重复的分摊成员";
        if (request.Remark?.Length > 500) return "备注不能超过 500 个字符";
        if (splitMethod == SplitMethod.Manual)
        {
            if (request.ManualShares.Count != request.ParticipantMembershipIds.Count
                || request.ManualShares.Any(x => x.Amount <= 0 || decimal.Round(x.Amount, 2) != x.Amount)
                || request.ManualShares.Select(x => x.MembershipId).Distinct().Count() != request.ManualShares.Count
                || request.ManualShares.Sum(x => x.Amount) != request.Amount
                || request.ManualShares.Any(x => !request.ParticipantMembershipIds.Contains(x.MembershipId)))
                return "手工分摊金额必须均大于 0、精确到分，且合计等于账目金额";
        }
        else if (request.ManualShares.Count != 0)
        {
            return "平均分摊不应包含手工金额";
        }

        return null;
    }

    private static void ApplyEntryFields(ExpenseEntry entry, SaveExpenseEntryRequest request, DateTime now)
    {
        entry.Purpose = request.Purpose.Trim();
        entry.OccurredAtUtc = request.OccurredAtUtc.UtcDateTime;
        entry.Category = Enum.Parse<PresetCategory>(request.Category, true);
        entry.Amount = request.Amount;
        entry.Remark = NormalizeRemark(request.Remark);
        entry.LastModifiedAtUtc = now;
        entry.Version++;
    }

    private static object CreateEntrySnapshot(ExpenseEntry entry) => new
    {
        entry.Purpose,
        entry.OccurredAtUtc,
        Category = entry.Category.ToString(),
        entry.Amount,
        entry.Remark,
        entry.Status
    };

    private void AddChangeRecord(
        ExpenseEntry entry,
        Guid operatorUserId,
        object before,
        SaveExpenseEntryRequest after,
        DateTime now)
    {
        db.ChangeRecords.Add(new ChangeRecord
        {
            LedgerId = entry.LedgerId,
            EntryId = entry.Id,
            ChangeNo = entry.Version,
            OperatorUserId = operatorUserId,
            ChangedAtUtc = now,
            BeforeSnapshot = JsonSerializer.Serialize(before, JsonOptions),
            AfterSnapshot = JsonSerializer.Serialize(after, JsonOptions)
        });
    }

    private void AddAudit(
        Guid ledgerId,
        Guid actorUserId,
        LedgerActionType action,
        string targetType,
        Guid targetId,
        object details,
        AuthRequestMetadata metadata,
        DateTime now) =>
        db.AuditLogs.Add(new AuditLog
        {
            LedgerId = ledgerId,
            ActorUserId = actorUserId,
            Action = action,
            TargetType = targetType,
            TargetId = targetId,
            Result = OperationResult.Succeeded,
            RequestId = NormalizeRequestId(metadata.RequestId),
            Details = JsonSerializer.Serialize(details, JsonOptions),
            CreatedAtUtc = now
        });

    private static DateTimeOffset ToOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static string? NormalizeRemark(string? remark) =>
        string.IsNullOrWhiteSpace(remark) ? null : remark.Trim();

    private static string NormalizeRequestId(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return Guid.NewGuid().ToString("N");
        var normalized = value.Trim();
        return normalized.Length <= 64 ? normalized : normalized[..64];
    }

    private static LedgerServiceResult<T> Failure<T>(string code, string message) =>
        LedgerServiceResult<T>.Failure(code, message);
}
