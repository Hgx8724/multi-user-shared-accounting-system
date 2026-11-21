namespace ExpenseSplit.Application.Accounts;

public sealed record AccountClosureBlocker(
    Guid LedgerId,
    AccountClosureBlockerType Type);
