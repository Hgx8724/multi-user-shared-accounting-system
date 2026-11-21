namespace ExpenseSplit.Domain.Ledgers;

public sealed class LedgerInvitation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LedgerId { get; set; }
    public Guid InvitedByMembershipId { get; set; }
    public string InviteCodeHash { get; set; } = string.Empty;
    public LedgerRole Role { get; set; } = LedgerRole.Member;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? AcceptedAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
}
