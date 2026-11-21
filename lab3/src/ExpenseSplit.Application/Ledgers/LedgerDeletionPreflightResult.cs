namespace ExpenseSplit.Application.Ledgers;

public sealed record LedgerDeletionPreflightResult(
    IReadOnlyList<LedgerDeletionBlocker> Blockers)
{
    public bool CanDelete => Blockers.Count == 0;
}
