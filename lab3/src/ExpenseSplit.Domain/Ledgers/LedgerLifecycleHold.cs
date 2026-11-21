namespace ExpenseSplit.Domain.Ledgers;

public sealed class LedgerLifecycleHold
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LedgerId { get; set; }
    public LedgerLifecycleHoldType HoldType { get; set; }
    public LedgerLifecycleHoldStatus Status { get; set; } = LedgerLifecycleHoldStatus.Active;
    public string Reason { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAtUtc { get; set; }
    public DateTime? ReleasedAtUtc { get; set; }
    public Guid CreatedByUserId { get; set; }
    public Guid? ReleasedByUserId { get; set; }
    public long Version { get; set; }
}
