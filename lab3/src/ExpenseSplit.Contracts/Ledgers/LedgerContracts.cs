namespace ExpenseSplit.Contracts.Ledgers;

public sealed record CreateLedgerRequest(string Name);

/// <summary>请求账本逻辑删除的参数。</summary>
public sealed record RequestLedgerDeletionRequest(long ExpectedVersion, string? Reason);

public sealed record LedgerSummaryResponse(
    Guid Id,
    string Name,
    string Status,
    string Role,
    int MemberCount,
    decimal MonthlyExpense,
    DateTime CreatedAtUtc,
    long Version = 0,
    DateTimeOffset? DeletionScheduledAtUtc = null);
