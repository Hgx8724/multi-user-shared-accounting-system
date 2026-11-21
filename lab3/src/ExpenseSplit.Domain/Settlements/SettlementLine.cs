namespace ExpenseSplit.Domain.Settlements;

public sealed class SettlementLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LedgerId { get; set; }
    public Guid ReportId { get; set; }
    public Guid MembershipId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public long ShareTotalCents { get; set; }
    public long NetAmountCents { get; set; }
    public string Currency { get; set; } = "CNY";
}
