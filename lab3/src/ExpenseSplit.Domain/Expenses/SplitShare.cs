namespace ExpenseSplit.Domain.Expenses;

public sealed class SplitShare
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LedgerId { get; set; }
    public Guid SplitPlanId { get; set; }
    public Guid MembershipId { get; set; }
    public long AmountCents { get; set; }
    public int RoundingAdjustmentCents { get; set; }
}
