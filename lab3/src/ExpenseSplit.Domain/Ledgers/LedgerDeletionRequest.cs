namespace ExpenseSplit.Domain.Ledgers;

public sealed class LedgerDeletionRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LedgerId { get; set; }
    public Guid RequestedByUserId { get; set; }
    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime ExecuteAfterUtc { get; set; }
    public LedgerDeletionRequestStatus Status { get; set; } = LedgerDeletionRequestStatus.Pending;
    public string? Reason { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public DateTime? ExecutedAtUtc { get; set; }
    public long Version { get; set; }
    public string? IdempotencyKey { get; set; }
    public string? CancellationIdempotencyKey { get; set; }
}
