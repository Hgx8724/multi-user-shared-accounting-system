namespace ExpenseSplit.Domain.Ledgers;

public sealed class LedgerOwnershipTransfer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LedgerId { get; set; }
    public Guid FromMembershipId { get; set; }
    public Guid ToMembershipId { get; set; }
    public LedgerOwnershipTransferStatus Status { get; set; } = LedgerOwnershipTransferStatus.Pending;
    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
    public long Version { get; set; }
}
