namespace ExpenseSplit.Domain.Settlements;

public sealed class SettlementReport
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LedgerId { get; set; }
    public Guid GeneratedByMembershipId { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
    public long TotalAmountCents { get; set; }
    public SettlementReportStatus Status { get; set; } = SettlementReportStatus.Generated;
}
