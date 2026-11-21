namespace ExpenseSplit.Application.Ledgers;

public enum LedgerDeletionBlockerType
{
    OwnerRequired,
    InvalidStatus,
    PendingApprovals,
    UnsettledEntries,
    OwnershipTransferInProgress,
    ActiveLifecycleHold
}
