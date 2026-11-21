namespace ExpenseSplit.Domain.Ledgers;

public enum LedgerOwnershipTransferStatus
{
    Pending,
    Cancelled,
    Completed,
    Rejected,
    Expired
}
