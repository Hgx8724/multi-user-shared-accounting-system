namespace ExpenseSplit.Contracts.Ledgers;

public sealed record CreateLedgerRequest(string Name);

public sealed record LedgerSummaryResponse(
    Guid Id,
    string Name,
    string Status,
    string Role,
    int MemberCount,
    decimal MonthlyExpense,
    DateTime CreatedAtUtc);
