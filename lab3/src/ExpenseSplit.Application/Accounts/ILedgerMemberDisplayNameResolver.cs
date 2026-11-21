namespace ExpenseSplit.Application.Accounts;

public interface ILedgerMemberDisplayNameResolver
{
    string Resolve(LedgerMemberDisplayNameSource source);
}
