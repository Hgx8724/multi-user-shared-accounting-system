namespace ExpenseSplit.Application.Accounts;

public sealed record LedgerMemberDisplayNameSource(
    Guid UserId,
    string Username,
    string? LedgerRemark);
