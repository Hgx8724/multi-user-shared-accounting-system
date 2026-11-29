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

public sealed class LedgerService(
    ExpenseSplitDbContext db,
    ILedgerWriteLock ledgerWriteLock) : ILedgerService
{
    public async Task<LedgerServiceResult<IReadOnlyList<LedgerSummaryResponse>>> ListAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var memberships = await db.LedgerMemberships
            .AsNoTracking()
            .Where(x => x.UserId == userId && x.Status == MembershipStatus.Active)
            .Select(x => new { x.LedgerId, x.Role })
            .ToListAsync(cancellationToken);

        var ledgerIds = memberships.Select(x => x.LedgerId).Distinct().ToArray();
        var ownerLedgerIds = memberships
            .Where(x => x.Role == LedgerRole.Owner)
            .Select(x => x.LedgerId)
            .ToArray();
        if (ledgerIds.Length == 0)
        {
            return LedgerServiceResult<IReadOnlyList<LedgerSummaryResponse>>.Success(
                []);
        }

        var ledgers = await db.Ledgers
            .AsNoTracking()
            .Where(x => ledgerIds.Contains(x.Id)
                && (x.Status == LedgerStatus.Active
                    || x.Status == LedgerStatus.Archived
                    || (x.Status == LedgerStatus.PendingDeletion && ownerLedgerIds.Contains(x.Id))))
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        if (ledgers.Count == 0)
        {
            return LedgerServiceResult<IReadOnlyList<LedgerSummaryResponse>>.Success(
                []);
        }

        var visibleLedgerIds = ledgers.Select(x => x.Id).ToArray();
        var memberCounts = await db.LedgerMemberships
            .AsNoTracking()
            .Where(x => visibleLedgerIds.Contains(x.LedgerId) && x.Status == MembershipStatus.Active)
            .GroupBy(x => x.LedgerId)
            .Select(group => new { LedgerId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(x => x.LedgerId, x => x.Count, cancellationToken);

        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var nextMonthStart = monthStart.AddMonths(1);
        var monthlyExpenses = await db.ExpenseEntries
            .AsNoTracking()
            .Where(x => visibleLedgerIds.Contains(x.LedgerId)
                && x.OccurredAtUtc >= monthStart
                && x.OccurredAtUtc < nextMonthStart
                && (x.Status == EntryStatus.Active || x.Status == EntryStatus.Settled))
            .GroupBy(x => x.LedgerId)
            .Select(group => new { LedgerId = group.Key, Amount = group.Sum(x => x.Amount) })
            .ToDictionaryAsync(x => x.LedgerId, x => x.Amount, cancellationToken);

        var roles = memberships.ToDictionary(x => x.LedgerId, x => x.Role);
        var result = ledgers.Select(ledger => new LedgerSummaryResponse(
            ledger.Id,
            ledger.Name,
            ledger.Status.ToString(),
            roles[ledger.Id].ToString(),
            memberCounts.GetValueOrDefault(ledger.Id),
            monthlyExpenses.GetValueOrDefault(ledger.Id),
            ledger.CreatedAtUtc,
            ledger.Version,
            ToUtcOffset(ledger.DeletionScheduledAtUtc))).ToArray();

        return LedgerServiceResult<IReadOnlyList<LedgerSummaryResponse>>.Success(result);
    }

    public async Task<LedgerServiceResult<LedgerSummaryResponse>> CreateAsync(
        Guid userId,
        string name,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default)
    {
        var normalizedName = name?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedName))
        {
            return LedgerServiceResult<LedgerSummaryResponse>.Failure(
                "validation_failed",
                "请检查账本名称",
                new Dictionary<string, string> { ["name"] = "请输入账本名称" });
        }

        if (normalizedName.Length > 100)
        {
            return LedgerServiceResult<LedgerSummaryResponse>.Failure(
                "validation_failed",
                "请检查账本名称",
                new Dictionary<string, string> { ["name"] = "账本名称不能超过 100 个字符" });
        }

        var userIsActive = await db.UserAccounts
            .AsNoTracking()
            .AnyAsync(x => x.Id == userId && x.Status == AccountStatus.Active, cancellationToken);
        if (!userIsActive)
        {
            return LedgerServiceResult<LedgerSummaryResponse>.Failure(
                "account_unavailable",
                "账号当前不可用");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var now = DateTime.UtcNow;
        var ledger = new Ledger
        {
            Name = normalizedName,
            OwnerUserId = userId,
            Status = LedgerStatus.Active,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            Version = 1
        };
        var ownerMembership = new LedgerMembership
        {
            LedgerId = ledger.Id,
            UserId = userId,
            Status = MembershipStatus.Active,
            Role = LedgerRole.Owner,
            JoinedAtUtc = now,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        var auditLog = new AuditLog
        {
            LedgerId = ledger.Id,
            ActorUserId = userId,
            Action = LedgerActionType.Create,
            TargetType = "Ledger",
            TargetId = ledger.Id,
            Result = OperationResult.Succeeded,
            RequestId = NormalizeRequestId(metadata.RequestId),
            Details = JsonSerializer.Serialize(new { ledger.Name, role = LedgerRole.Owner.ToString() }),
            CreatedAtUtc = now
        };

        db.AddRange(ledger, ownerMembership, auditLog);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return LedgerServiceResult<LedgerSummaryResponse>.Success(
            new LedgerSummaryResponse(
                ledger.Id,
                ledger.Name,
                ledger.Status.ToString(),
                LedgerRole.Owner.ToString(),
                1,
                0m,
                ledger.CreatedAtUtc,
                ledger.Version,
                ToUtcOffset(ledger.DeletionScheduledAtUtc)));
    }

    public async Task<LedgerServiceResult<LedgerSummaryResponse>> RequestDeletionAsync(
        Guid ledgerId,
        Guid userId,
        long expectedVersion,
        string idempotencyKey,
        string? reason,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default)
    {
        var key = NormalizeIdempotencyKey(idempotencyKey);
        if (key is null || reason?.Length > 500)
        {
            return LedgerServiceResult<LedgerSummaryResponse>.Failure(
                "validation_failed", "请提供有效的幂等键和删除原因（最多 500 个字符）");
        }

        var previousRequest = await db.LedgerDeletionRequests.AsNoTracking()
            .SingleOrDefaultAsync(x => x.LedgerId == ledgerId
                && x.RequestedByUserId == userId
                && x.IdempotencyKey == key, cancellationToken);
        if (previousRequest is not null)
        {
            return await GetCurrentSummaryAsync(ledgerId, userId, cancellationToken);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await db.Ledgers.AnyAsync(x => x.Id == ledgerId, cancellationToken))
        {
            return LedgerServiceResult<LedgerSummaryResponse>.Failure("ledger_not_found", "账本不存在或无权访问");
        }

        await ledgerWriteLock.AcquireAsync(ledgerId, cancellationToken);
        var ledger = await db.Ledgers.SingleAsync(x => x.Id == ledgerId, cancellationToken);
        var actor = await db.LedgerMemberships.SingleOrDefaultAsync(x => x.LedgerId == ledgerId
            && x.UserId == userId && x.Status == MembershipStatus.Active, cancellationToken);
        if (actor?.Role != LedgerRole.Owner || ledger.OwnerUserId != userId)
        {
            return LedgerServiceResult<LedgerSummaryResponse>.Failure("forbidden", "只有账本所有者可以删除账本");
        }

        previousRequest = await db.LedgerDeletionRequests.SingleOrDefaultAsync(x => x.LedgerId == ledgerId
            && x.RequestedByUserId == userId
            && x.IdempotencyKey == key, cancellationToken);
        if (previousRequest is not null)
        {
            await transaction.CommitAsync(cancellationToken);
            return await GetCurrentSummaryAsync(ledgerId, userId, cancellationToken);
        }

        if (ledger.Version != expectedVersion)
        {
            return LedgerServiceResult<LedgerSummaryResponse>.Failure(
                "ledger_version_conflict", "账本已发生变化，请刷新后重试");
        }

        var snapshot = new LedgerDeletionSnapshot(
            userId,
            ledger.OwnerUserId,
            ledger.Status,
            await db.ApprovalRequests.AnyAsync(x => x.LedgerId == ledgerId && x.Status == ApprovalStatus.Pending, cancellationToken),
            await db.ExpenseEntries.AnyAsync(x => x.LedgerId == ledgerId && x.Status == EntryStatus.Active, cancellationToken),
            await db.LedgerOwnershipTransfers.AnyAsync(x => x.LedgerId == ledgerId
                && x.Status == LedgerOwnershipTransferStatus.Pending, cancellationToken),
            await db.LedgerLifecycleHolds.AnyAsync(x => x.LedgerId == ledgerId
                && x.Status == LedgerLifecycleHoldStatus.Active, cancellationToken));
        var preflight = LedgerDeletionPolicy.Evaluate(snapshot);
        if (!preflight.CanDelete)
        {
            var blockers = string.Join("、", preflight.Blockers.Select(x => DeletionBlockerLabel(x.Type)));
            return LedgerServiceResult<LedgerSummaryResponse>.Failure(
                "ledger_deletion_blocked", $"当前账本不能删除：{blockers}。");
        }

        var now = DateTime.UtcNow;
        var executeAfter = now.AddDays(7);
        ledger.RequestDeletion(userId, now, executeAfter, reason);
        var deletionRequest = new LedgerDeletionRequest
        {
            LedgerId = ledgerId,
            RequestedByUserId = userId,
            RequestedAtUtc = now,
            ExecuteAfterUtc = executeAfter,
            Status = LedgerDeletionRequestStatus.Pending,
            Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
            Version = 1,
            IdempotencyKey = key
        };
        db.LedgerDeletionRequests.Add(deletionRequest);

        var invitations = await db.LedgerInvitations
            .Where(x => x.LedgerId == ledgerId && x.AcceptedAtUtc == null && x.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var invitation in invitations) invitation.RevokedAtUtc = now;

        var memberIds = await db.LedgerMemberships.AsNoTracking()
            .Where(x => x.LedgerId == ledgerId && x.Status == MembershipStatus.Active)
            .Select(x => x.UserId)
            .ToListAsync(cancellationToken);
        db.Notifications.AddRange(memberIds.Select(memberId => new Notification
        {
            RecipientUserId = memberId,
            LedgerId = ledgerId,
            Type = NotificationType.LedgerDeletionRequested,
            Content = $"账本“{ledger.Name}”已申请删除，将于 {executeAfter:yyyy-MM-dd HH:mm} UTC 后删除；所有者可在此之前取消。",
            CreatedAtUtc = now
        }));
        db.AuditLogs.Add(new AuditLog
        {
            LedgerId = ledgerId,
            ActorUserId = userId,
            Action = LedgerActionType.DeleteLedger,
            TargetType = "LedgerDeletionRequest",
            TargetId = deletionRequest.Id,
            Result = OperationResult.Succeeded,
            RequestId = NormalizeRequestId(metadata.RequestId),
            Details = JsonSerializer.Serialize(new { ledgerId, executeAfter, reason = deletionRequest.Reason }),
            CreatedAtUtc = now
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetCurrentSummaryAsync(ledgerId, userId, cancellationToken);
    }

    public async Task<LedgerServiceResult<LedgerSummaryResponse>> CancelDeletionAsync(
        Guid ledgerId,
        Guid userId,
        string idempotencyKey,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default)
    {
        var key = NormalizeIdempotencyKey(idempotencyKey);
        if (key is null)
        {
            return LedgerServiceResult<LedgerSummaryResponse>.Failure(
                "validation_failed", "请提供有效的幂等键");
        }

        var previousCancellation = await db.LedgerDeletionRequests.AsNoTracking()
            .SingleOrDefaultAsync(x => x.LedgerId == ledgerId
                && x.RequestedByUserId == userId
                && x.CancellationIdempotencyKey == key, cancellationToken);
        if (previousCancellation is not null)
        {
            return await GetCurrentSummaryAsync(ledgerId, userId, cancellationToken);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await db.Ledgers.AnyAsync(x => x.Id == ledgerId, cancellationToken))
        {
            return LedgerServiceResult<LedgerSummaryResponse>.Failure("ledger_not_found", "账本不存在或无权访问");
        }

        await ledgerWriteLock.AcquireAsync(ledgerId, cancellationToken);
        var ledger = await db.Ledgers.SingleAsync(x => x.Id == ledgerId, cancellationToken);
        var actor = await db.LedgerMemberships.SingleOrDefaultAsync(x => x.LedgerId == ledgerId
            && x.UserId == userId && x.Status == MembershipStatus.Active, cancellationToken);
        if (actor?.Role != LedgerRole.Owner || ledger.OwnerUserId != userId)
        {
            return LedgerServiceResult<LedgerSummaryResponse>.Failure("forbidden", "只有账本所有者可以取消删除");
        }

        previousCancellation = await db.LedgerDeletionRequests.SingleOrDefaultAsync(x => x.LedgerId == ledgerId
            && x.RequestedByUserId == userId
            && x.CancellationIdempotencyKey == key, cancellationToken);
        if (previousCancellation is not null)
        {
            await transaction.CommitAsync(cancellationToken);
            return await GetCurrentSummaryAsync(ledgerId, userId, cancellationToken);
        }

        var pendingRequest = await db.LedgerDeletionRequests.SingleOrDefaultAsync(x => x.LedgerId == ledgerId
            && x.Status == LedgerDeletionRequestStatus.Pending, cancellationToken);
        if (ledger.Status != LedgerStatus.PendingDeletion || pendingRequest is null)
        {
            return LedgerServiceResult<LedgerSummaryResponse>.Failure("deletion_not_pending", "该账本当前没有待处理的删除请求");
        }

        var now = DateTime.UtcNow;
        if (now >= pendingRequest.ExecuteAfterUtc)
        {
            return LedgerServiceResult<LedgerSummaryResponse>.Failure(
                "deletion_grace_period_expired", "账本删除冷静期已结束，无法取消删除");
        }

        ledger.CancelDeletion(now);
        pendingRequest.Status = LedgerDeletionRequestStatus.Cancelled;
        pendingRequest.CancelledAtUtc = now;
        pendingRequest.CancellationIdempotencyKey = key;
        pendingRequest.Version++;

        var memberIds = await db.LedgerMemberships.AsNoTracking()
            .Where(x => x.LedgerId == ledgerId && x.Status == MembershipStatus.Active)
            .Select(x => x.UserId)
            .ToListAsync(cancellationToken);
        db.Notifications.AddRange(memberIds.Select(memberId => new Notification
        {
            RecipientUserId = memberId,
            LedgerId = ledgerId,
            Type = NotificationType.LedgerDeletionCancelled,
            Content = $"账本“{ledger.Name}”的删除请求已取消，账本可以继续使用。",
            CreatedAtUtc = now
        }));
        db.AuditLogs.Add(new AuditLog
        {
            LedgerId = ledgerId,
            ActorUserId = userId,
            Action = LedgerActionType.CancelLedgerDeletion,
            TargetType = "LedgerDeletionRequest",
            TargetId = pendingRequest.Id,
            Result = OperationResult.Succeeded,
            RequestId = NormalizeRequestId(metadata.RequestId),
            Details = JsonSerializer.Serialize(new { ledgerId, pendingRequest.Id }),
            CreatedAtUtc = now
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetCurrentSummaryAsync(ledgerId, userId, cancellationToken);
    }

    public async Task<int> ProcessDueDeletionRequestsAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var dueLedgerIds = await db.LedgerDeletionRequests.AsNoTracking()
            .Where(x => x.Status == LedgerDeletionRequestStatus.Pending && x.ExecuteAfterUtc <= now)
            .Select(x => x.LedgerId)
            .Distinct()
            .ToListAsync(cancellationToken);
        var processedCount = 0;

        foreach (var ledgerId in dueLedgerIds)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            if (!await db.Ledgers.AnyAsync(x => x.Id == ledgerId, cancellationToken)) continue;
            await ledgerWriteLock.AcquireAsync(ledgerId, cancellationToken);

            var ledger = await db.Ledgers.SingleAsync(x => x.Id == ledgerId, cancellationToken);
            var deletionRequest = await db.LedgerDeletionRequests.SingleOrDefaultAsync(x => x.LedgerId == ledgerId
                && x.Status == LedgerDeletionRequestStatus.Pending, cancellationToken);
            var executedAt = DateTime.UtcNow;
            if (ledger.Status != LedgerStatus.PendingDeletion
                || deletionRequest is null
                || deletionRequest.ExecuteAfterUtc > executedAt)
            {
                await transaction.CommitAsync(cancellationToken);
                continue;
            }

            var hasActiveOwnerMembership = await db.LedgerMemberships.AnyAsync(x => x.LedgerId == ledgerId
                && x.UserId == deletionRequest.RequestedByUserId
                && x.Role == LedgerRole.Owner
                && x.Status == MembershipStatus.Active, cancellationToken);
            var preflight = LedgerDeletionPolicy.Evaluate(new LedgerDeletionSnapshot(
                hasActiveOwnerMembership ? deletionRequest.RequestedByUserId : Guid.Empty,
                ledger.OwnerUserId,
                LedgerStatus.Active,
                await db.ApprovalRequests.AnyAsync(x => x.LedgerId == ledgerId && x.Status == ApprovalStatus.Pending, cancellationToken),
                await db.ExpenseEntries.AnyAsync(x => x.LedgerId == ledgerId && x.Status == EntryStatus.Active, cancellationToken),
                await db.LedgerOwnershipTransfers.AnyAsync(x => x.LedgerId == ledgerId
                    && x.Status == LedgerOwnershipTransferStatus.Pending, cancellationToken),
                await db.LedgerLifecycleHolds.AnyAsync(x => x.LedgerId == ledgerId
                    && x.Status == LedgerLifecycleHoldStatus.Active, cancellationToken)));

            var memberMemberships = await db.LedgerMemberships
                .Where(x => x.LedgerId == ledgerId && x.Status == MembershipStatus.Active)
                .ToListAsync(cancellationToken);
            if (!preflight.CanDelete)
            {
                ledger.CancelDeletion(executedAt);
                deletionRequest.Status = LedgerDeletionRequestStatus.Cancelled;
                deletionRequest.CancelledAtUtc = executedAt;
                deletionRequest.Version++;
                foreach (var membership in memberMemberships)
                {
                    db.Notifications.Add(new Notification
                    {
                        RecipientUserId = membership.UserId,
                        LedgerId = ledgerId,
                        Type = NotificationType.LedgerDeletionCancelled,
                        Content = $"账本“{ledger.Name}”因删除条件发生变化，删除请求已自动取消。",
                        CreatedAtUtc = executedAt
                    });
                }
                db.AuditLogs.Add(new AuditLog
                {
                    LedgerId = ledgerId,
                    ActorUserId = null,
                    Action = LedgerActionType.CancelLedgerDeletion,
                    TargetType = "LedgerDeletionRequest",
                    TargetId = deletionRequest.Id,
                    Result = OperationResult.Succeeded,
                    RequestId = deletionRequest.Id.ToString("N"),
                    Details = JsonSerializer.Serialize(new
                    {
                        ledgerId,
                        action = "AutomaticallyCancelled",
                        blockers = preflight.Blockers.Select(x => x.Type.ToString())
                    }),
                    CreatedAtUtc = executedAt
                });
            }
            else
            {
                ledger.CompleteDeletion(
                    deletionRequest.RequestedByUserId,
                    executedAt,
                    executedAt.AddYears(2));
                deletionRequest.Status = LedgerDeletionRequestStatus.Executed;
                deletionRequest.ExecutedAtUtc = executedAt;
                deletionRequest.Version++;
                foreach (var membership in memberMemberships)
                {
                    membership.Status = MembershipStatus.Inactive;
                    membership.LeftAtUtc = executedAt;
                    membership.UpdatedAtUtc = executedAt;
                    db.Notifications.Add(new Notification
                    {
                        RecipientUserId = membership.UserId,
                        LedgerId = ledgerId,
                        Type = NotificationType.LedgerDeleted,
                        Content = $"账本“{ledger.Name}”已完成逻辑删除，历史数据仍按保留策略保存。",
                        CreatedAtUtc = executedAt
                    });
                }

                var pendingInvitations = await db.LedgerInvitations
                    .Where(x => x.LedgerId == ledgerId && x.AcceptedAtUtc == null && x.RevokedAtUtc == null)
                    .ToListAsync(cancellationToken);
                foreach (var invitation in pendingInvitations) invitation.RevokedAtUtc = executedAt;
                db.AuditLogs.Add(new AuditLog
                {
                    LedgerId = ledgerId,
                    ActorUserId = deletionRequest.RequestedByUserId,
                    Action = LedgerActionType.DeleteLedger,
                    TargetType = "Ledger",
                    TargetId = ledgerId,
                    Result = OperationResult.Succeeded,
                    RequestId = deletionRequest.Id.ToString("N"),
                    Details = JsonSerializer.Serialize(new
                    {
                        ledgerId,
                        action = "DeletionCompleted",
                        retentionUntilUtc = ledger.RetentionUntilUtc
                    }),
                    CreatedAtUtc = executedAt
                });
            }

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            processedCount++;
        }

        return processedCount;
    }

    private async Task<LedgerServiceResult<LedgerSummaryResponse>> GetCurrentSummaryAsync(
        Guid ledgerId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var result = await ListAsync(userId, cancellationToken);
        var summary = result.Value?.SingleOrDefault(x => x.Id == ledgerId);
        return summary is null
            ? LedgerServiceResult<LedgerSummaryResponse>.Failure("ledger_not_found", "账本不存在或无权访问")
            : LedgerServiceResult<LedgerSummaryResponse>.Success(summary);
    }

    private static DateTimeOffset? ToUtcOffset(DateTime? value) => value is null
        ? null
        : new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc));

    private static string? NormalizeIdempotencyKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        var normalized = key.Trim();
        return normalized.Length <= 64 ? normalized : null;
    }

    private static string DeletionBlockerLabel(LedgerDeletionBlockerType type) => type switch
    {
        LedgerDeletionBlockerType.OwnerRequired => "仅所有者可删除",
        LedgerDeletionBlockerType.InvalidStatus => "账本状态不允许删除",
        LedgerDeletionBlockerType.PendingApprovals => "存在待审核申请",
        LedgerDeletionBlockerType.UnsettledEntries => "存在未结清账目",
        LedgerDeletionBlockerType.OwnershipTransferInProgress => "存在进行中的所有权转让",
        LedgerDeletionBlockerType.ActiveLifecycleHold => "账本存在有效保留锁",
        _ => "存在未满足的删除条件"
    };

    private static string NormalizeRequestId(string? requestId)
    {
        if (string.IsNullOrWhiteSpace(requestId))
        {
            return Guid.NewGuid().ToString("N");
        }

        var normalized = requestId.Trim();
        return normalized.Length <= 64 ? normalized : normalized[..64];
    }
}
