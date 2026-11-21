namespace ExpenseSplit.Domain.Expenses;

public sealed class ExpenseSplitPlan
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LedgerId { get; set; }
    public Guid EntryId { get; set; }
    public SplitMethod StrategyType { get; set; }
    public int ParticipantCount { get; set; }
    public long TotalCents { get; set; }
    public long RoundingCursorBefore { get; set; }
    public long RoundingCursorAfter { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
