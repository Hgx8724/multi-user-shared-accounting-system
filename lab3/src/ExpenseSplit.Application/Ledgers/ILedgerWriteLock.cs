namespace ExpenseSplit.Application.Ledgers;

public interface ILedgerWriteLock
{
    Task AcquireAsync(Guid ledgerId, CancellationToken cancellationToken = default);
}
