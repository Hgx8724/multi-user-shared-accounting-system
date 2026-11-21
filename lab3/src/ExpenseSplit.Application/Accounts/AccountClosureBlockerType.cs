namespace ExpenseSplit.Application.Accounts;

public enum AccountClosureBlockerType
{
    OwnedActiveLedger,
    OwnedArchivedLedgerWithUnsettledEntries,
    OwnedPendingDeletionLedger
}
