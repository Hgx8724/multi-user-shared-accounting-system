using ExpenseSplit.Domain.Ledgers;

namespace ExpenseSplit.Application.Ledgers;

public static class LedgerDeletionPolicy
{
    public static LedgerDeletionPreflightResult Evaluate(LedgerDeletionSnapshot ledger)
    {
        ArgumentNullException.ThrowIfNull(ledger);

        var blockers = new List<LedgerDeletionBlocker>();

        if (ledger.ActorUserId == Guid.Empty || ledger.ActorUserId != ledger.OwnerUserId)
        {
            blockers.Add(new LedgerDeletionBlocker(LedgerDeletionBlockerType.OwnerRequired));
        }

        if (ledger.Status is not (LedgerStatus.Active or LedgerStatus.Archived))
        {
            blockers.Add(new LedgerDeletionBlocker(LedgerDeletionBlockerType.InvalidStatus));
        }

        AddIf(ledger.HasPendingApprovals, LedgerDeletionBlockerType.PendingApprovals);
        AddIf(ledger.HasUnsettledEntries, LedgerDeletionBlockerType.UnsettledEntries);
        AddIf(ledger.HasOwnershipTransferInProgress, LedgerDeletionBlockerType.OwnershipTransferInProgress);
        AddIf(ledger.HasActiveLifecycleHold, LedgerDeletionBlockerType.ActiveLifecycleHold);

        return new LedgerDeletionPreflightResult(blockers);

        void AddIf(bool condition, LedgerDeletionBlockerType type)
        {
            if (condition)
            {
                blockers.Add(new LedgerDeletionBlocker(type));
            }
        }
    }
}
