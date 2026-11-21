namespace ExpenseSplit.Domain.Expenses;

public sealed class RoundingAllocationState
{
    public Guid LedgerId { get; set; }
    public Guid UserId { get; set; }
    public string Numerator { get; set; } = "0";
    public string Denominator { get; set; } = "1";
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public long Version { get; set; }
}
