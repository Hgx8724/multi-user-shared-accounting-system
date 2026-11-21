using ExpenseSplit.Application.Accounts;
using ExpenseSplit.Domain.Ledgers;

namespace ExpenseSplit.Tests.Application;

public sealed class AccountClosurePolicyTests
{
    [Fact]
    public void Evaluate_AllowsMemberWithHistoricalUnsettledEntries()
    {
        var result = AccountClosurePolicy.Evaluate(
        [
            new AccountClosureLedgerSnapshot(Guid.NewGuid(), false, LedgerStatus.Active, true)
        ]);

        Assert.True(result.CanClose);
        Assert.Empty(result.Blockers);
    }

    [Fact]
    public void Evaluate_BlocksOwnedActiveLedger()
    {
        var ledgerId = Guid.NewGuid();

        var result = AccountClosurePolicy.Evaluate(
        [
            new AccountClosureLedgerSnapshot(ledgerId, true, LedgerStatus.Active, true)
        ]);

        var blocker = Assert.Single(result.Blockers);
        Assert.Equal(ledgerId, blocker.LedgerId);
        Assert.Equal(AccountClosureBlockerType.OwnedActiveLedger, blocker.Type);
    }

    [Fact]
    public void Evaluate_BlocksArchivedOwnedLedgerWithUnsettledEntries()
    {
        var ledgerId = Guid.NewGuid();

        var result = AccountClosurePolicy.Evaluate(
        [
            new AccountClosureLedgerSnapshot(ledgerId, true, LedgerStatus.Archived, true)
        ]);

        var blocker = Assert.Single(result.Blockers);
        Assert.Equal(AccountClosureBlockerType.OwnedArchivedLedgerWithUnsettledEntries, blocker.Type);
    }

    [Fact]
    public void Evaluate_AllowsArchivedOwnedLedgerWithoutUnsettledEntries()
    {
        var result = AccountClosurePolicy.Evaluate(
        [
            new AccountClosureLedgerSnapshot(Guid.NewGuid(), true, LedgerStatus.Archived, false)
        ]);

        Assert.True(result.CanClose);
    }

    [Fact]
    public void Evaluate_BlocksOwnedPendingDeletionLedger()
    {
        var ledgerId = Guid.NewGuid();

        var result = AccountClosurePolicy.Evaluate(
        [
            new AccountClosureLedgerSnapshot(ledgerId, true, LedgerStatus.PendingDeletion, false)
        ]);

        var blocker = Assert.Single(result.Blockers);
        Assert.Equal(AccountClosureBlockerType.OwnedPendingDeletionLedger, blocker.Type);
    }

    [Fact]
    public void Evaluate_AllowsOwnedDeletedLedger()
    {
        var result = AccountClosurePolicy.Evaluate(
        [
            new AccountClosureLedgerSnapshot(Guid.NewGuid(), true, LedgerStatus.Deleted, true)
        ]);

        Assert.True(result.CanClose);
    }
}
