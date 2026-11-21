using ExpenseSplit.Application.Ledgers;
using ExpenseSplit.Domain.Ledgers;

namespace ExpenseSplit.Tests.Application;

public sealed class LedgerDeletionPolicyTests
{
    [Fact]
    public void Evaluate_AllowsOwnerOfActiveLedgerWithoutBlockers()
    {
        var ownerId = Guid.NewGuid();
        var result = LedgerDeletionPolicy.Evaluate(CreateSnapshot(ownerId, ownerId));

        Assert.True(result.CanDelete);
        Assert.Empty(result.Blockers);
    }

    [Fact]
    public void Evaluate_RequiresOwnerAndValidStatus()
    {
        var ownerId = Guid.NewGuid();
        var snapshot = CreateSnapshot(Guid.NewGuid(), ownerId) with
        {
            Status = LedgerStatus.PendingDeletion
        };

        var result = LedgerDeletionPolicy.Evaluate(snapshot);

        Assert.Contains(result.Blockers, blocker => blocker.Type == LedgerDeletionBlockerType.OwnerRequired);
        Assert.Contains(result.Blockers, blocker => blocker.Type == LedgerDeletionBlockerType.InvalidStatus);
    }

    [Fact]
    public void Evaluate_ReportsAllOperationalBlockers()
    {
        var ownerId = Guid.NewGuid();
        var snapshot = CreateSnapshot(ownerId, ownerId) with
        {
            HasPendingApprovals = true,
            HasUnsettledEntries = true,
            HasOwnershipTransferInProgress = true,
            HasActiveLifecycleHold = true
        };

        var result = LedgerDeletionPolicy.Evaluate(snapshot);

        Assert.False(result.CanDelete);
        Assert.Equal(4, result.Blockers.Count);
    }

    private static LedgerDeletionSnapshot CreateSnapshot(Guid actorId, Guid ownerId)
    {
        return new LedgerDeletionSnapshot(
            actorId,
            ownerId,
            LedgerStatus.Active,
            false,
            false,
            false,
            false);
    }
}
