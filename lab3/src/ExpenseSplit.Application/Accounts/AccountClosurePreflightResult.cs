namespace ExpenseSplit.Application.Accounts;

public sealed record AccountClosurePreflightResult(
    IReadOnlyList<AccountClosureBlocker> Blockers)
{
    public bool CanClose => Blockers.Count == 0;
}
