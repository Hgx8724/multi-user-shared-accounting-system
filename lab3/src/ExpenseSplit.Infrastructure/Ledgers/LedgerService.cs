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

public sealed class LedgerService(ExpenseSplitDbContext db) : ILedgerService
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
        if (ledgerIds.Length == 0)
        {
            return LedgerServiceResult<IReadOnlyList<LedgerSummaryResponse>>.Success(
                []);
        }

        var ledgers = await db.Ledgers
            .AsNoTracking()
            .Where(x => ledgerIds.Contains(x.Id)
                && (x.Status == LedgerStatus.Active || x.Status == LedgerStatus.Archived))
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
            ledger.CreatedAtUtc)).ToArray();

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
                ledger.CreatedAtUtc));
    }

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
