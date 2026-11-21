using ExpenseSplit.Domain.Ledgers;

namespace ExpenseSplit.Tests.Ledgers;

public sealed class LedgerTests
{
    [Fact]
    public void RequestDeletion_MovesLedgerToPendingDeletion()
    {
        var ledger = CreateLedger();
        var requestedBy = Guid.NewGuid();
        var requestedAt = new DateTime(2026, 11, 14, 8, 0, 0, DateTimeKind.Utc);
        var executeAfter = requestedAt.AddDays(7);

        ledger.RequestDeletion(requestedBy, requestedAt, executeAfter, "No longer needed");

        Assert.Equal(LedgerStatus.PendingDeletion, ledger.Status);
        Assert.Equal(requestedBy, ledger.DeletionRequestedByUserId);
        Assert.Equal(requestedAt, ledger.DeletionRequestedAtUtc);
        Assert.Equal(executeAfter, ledger.DeletionScheduledAtUtc);
        Assert.Equal("No longer needed", ledger.DeletionReason);
        Assert.Equal(1, ledger.Version);
    }

    [Fact]
    public void CancelDeletion_RestoresActiveLedger()
    {
        var ledger = CreateLedger();
        var requestedAt = new DateTime(2026, 11, 14, 8, 0, 0, DateTimeKind.Utc);

        ledger.RequestDeletion(Guid.NewGuid(), requestedAt, requestedAt.AddDays(7), null);
        ledger.CancelDeletion(requestedAt.AddDays(1));

        Assert.Equal(LedgerStatus.Active, ledger.Status);
        Assert.Null(ledger.DeletionRequestedAtUtc);
        Assert.Null(ledger.DeletionRequestedByUserId);
        Assert.Null(ledger.DeletionScheduledAtUtc);
        Assert.Null(ledger.DeletionReason);
        Assert.Equal(2, ledger.Version);
    }

    [Fact]
    public void CompleteDeletion_SetsRetentionPeriod()
    {
        var ledger = CreateLedger();
        var requestedAt = new DateTime(2026, 11, 14, 8, 0, 0, DateTimeKind.Utc);
        var completedAt = requestedAt.AddDays(7);
        var retentionUntil = completedAt.AddYears(2);
        var deletedBy = Guid.NewGuid();

        ledger.RequestDeletion(deletedBy, requestedAt, completedAt, null);
        ledger.CompleteDeletion(deletedBy, completedAt, retentionUntil);

        Assert.Equal(LedgerStatus.Deleted, ledger.Status);
        Assert.Equal(completedAt, ledger.DeletedAtUtc);
        Assert.Equal(deletedBy, ledger.DeletedByUserId);
        Assert.Equal(retentionUntil, ledger.RetentionUntilUtc);
        Assert.Equal(2, ledger.Version);
    }

    private static Ledger CreateLedger()
    {
        return new Ledger
        {
            Name = "Trip",
            OwnerUserId = Guid.NewGuid()
        };
    }
}
