using ExpenseSplit.Domain.Ledgers;

namespace ExpenseSplit.Application.Accounts;

public sealed record AccountClosureLedgerSnapshot(
    Guid LedgerId,
    bool IsOwner,
    LedgerStatus Status,
    bool HasUnsettledEntries);
