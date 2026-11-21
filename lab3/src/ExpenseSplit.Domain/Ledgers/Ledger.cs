namespace ExpenseSplit.Domain.Ledgers;

public sealed class Ledger
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public Guid OwnerUserId { get; set; }
    public LedgerStatus Status { get; set; } = LedgerStatus.Active;
    public long RoundingCursor { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ArchivedAtUtc { get; set; }
    public DateTime? DeletionRequestedAtUtc { get; set; }
    public Guid? DeletionRequestedByUserId { get; set; }
    public DateTime? DeletionScheduledAtUtc { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public Guid? DeletedByUserId { get; set; }
    public string? DeletionReason { get; set; }
    public DateTime? RetentionUntilUtc { get; set; }
    public long Version { get; set; }

    public void RequestDeletion(
        Guid requestedByUserId,
        DateTime requestedAtUtc,
        DateTime executeAfterUtc,
        string? reason)
    {
        EnsureUtc(requestedAtUtc);
        EnsureUtc(executeAfterUtc);
        ArgumentOutOfRangeException.ThrowIfEqual(requestedByUserId, Guid.Empty);

        if (Status is not (LedgerStatus.Active or LedgerStatus.Archived))
        {
            throw new InvalidOperationException("Only an active or archived ledger can request deletion.");
        }

        if (executeAfterUtc <= requestedAtUtc)
        {
            throw new ArgumentException("The deletion execution time must be after the request time.", nameof(executeAfterUtc));
        }

        if (reason?.Length > 500)
        {
            throw new ArgumentException("Deletion reason cannot exceed 500 characters.", nameof(reason));
        }

        Status = LedgerStatus.PendingDeletion;
        DeletionRequestedAtUtc = requestedAtUtc;
        DeletionRequestedByUserId = requestedByUserId;
        DeletionScheduledAtUtc = executeAfterUtc;
        DeletionReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        UpdatedAtUtc = requestedAtUtc;
        Version++;
    }

    public void CancelDeletion(DateTime cancelledAtUtc)
    {
        EnsureUtc(cancelledAtUtc);

        if (Status != LedgerStatus.PendingDeletion)
        {
            throw new InvalidOperationException("Only a pending-deletion ledger can cancel deletion.");
        }

        Status = LedgerStatus.Active;
        DeletionRequestedAtUtc = null;
        DeletionRequestedByUserId = null;
        DeletionScheduledAtUtc = null;
        DeletionReason = null;
        UpdatedAtUtc = cancelledAtUtc;
        Version++;
    }

    public void CompleteDeletion(
        Guid deletedByUserId,
        DateTime deletedAtUtc,
        DateTime retentionUntilUtc)
    {
        EnsureUtc(deletedAtUtc);
        EnsureUtc(retentionUntilUtc);
        ArgumentOutOfRangeException.ThrowIfEqual(deletedByUserId, Guid.Empty);

        if (Status != LedgerStatus.PendingDeletion)
        {
            throw new InvalidOperationException("Ledger deletion has not been requested.");
        }

        if (retentionUntilUtc <= deletedAtUtc)
        {
            throw new ArgumentException("Retention time must be after the deletion time.", nameof(retentionUntilUtc));
        }

        Status = LedgerStatus.Deleted;
        DeletedAtUtc = deletedAtUtc;
        DeletedByUserId = deletedByUserId;
        RetentionUntilUtc = retentionUntilUtc;
        UpdatedAtUtc = deletedAtUtc;
        Version++;
    }

    private static void EnsureUtc(DateTime value)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Ledger timestamps must use UTC.", nameof(value));
        }
    }
}
