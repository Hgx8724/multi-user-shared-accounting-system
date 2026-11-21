namespace ExpenseSplit.Domain.Settlements;

public sealed class SettlementReportEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LedgerId { get; set; }
    public Guid ReportId { get; set; }
    public Guid EntryId { get; set; }
    public long AmountCents { get; set; }
    public long EntryVersionAtSettlement { get; set; }
}
