namespace ExpenseSplit.Domain.Settlements;

public sealed class SettlementTransfer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LedgerId { get; set; }
    public Guid ReportId { get; set; }
    public Guid DebtorMembershipId { get; set; }
    public Guid CreditorMembershipId { get; set; }
    public long AmountCents { get; set; }
    public string Currency { get; set; } = "CNY";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
