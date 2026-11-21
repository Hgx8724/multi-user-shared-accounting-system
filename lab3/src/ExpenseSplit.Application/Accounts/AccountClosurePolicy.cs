using ExpenseSplit.Domain.Ledgers;

namespace ExpenseSplit.Application.Accounts;

public static class AccountClosurePolicy
{
    public static AccountClosurePreflightResult Evaluate(
        IEnumerable<AccountClosureLedgerSnapshot> ledgers)
    {
        ArgumentNullException.ThrowIfNull(ledgers);

        var blockers = new List<AccountClosureBlocker>();

        foreach (var ledger in ledgers)
        {
            if (!ledger.IsOwner)
            {
                continue;
            }

            if (ledger.Status == LedgerStatus.Active)
            {
                blockers.Add(new AccountClosureBlocker(
                    ledger.LedgerId,
                    AccountClosureBlockerType.OwnedActiveLedger));
                continue;
            }

            if (ledger.Status == LedgerStatus.PendingDeletion)
            {
                blockers.Add(new AccountClosureBlocker(
                    ledger.LedgerId,
                    AccountClosureBlockerType.OwnedPendingDeletionLedger));
                continue;
            }

            if (ledger.Status == LedgerStatus.Archived && ledger.HasUnsettledEntries)
            {
                blockers.Add(new AccountClosureBlocker(
                    ledger.LedgerId,
                    AccountClosureBlockerType.OwnedArchivedLedgerWithUnsettledEntries));
            }
        }

        return new AccountClosurePreflightResult(blockers);
    }
}
