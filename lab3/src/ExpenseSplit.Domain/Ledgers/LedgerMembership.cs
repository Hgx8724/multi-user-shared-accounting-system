namespace ExpenseSplit.Domain.Ledgers;

public sealed class LedgerMembership
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LedgerId { get; set; }
    public Guid UserId { get; set; }
    public MembershipStatus Status { get; set; } = MembershipStatus.Active;
    public LedgerRole Role { get; set; } = LedgerRole.Member;
    public string? Remark { get; set; }
    public DateTime JoinedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LeftAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
