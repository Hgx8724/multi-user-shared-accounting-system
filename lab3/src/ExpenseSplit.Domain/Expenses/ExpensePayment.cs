namespace ExpenseSplit.Domain.Expenses;

public sealed class ExpensePayment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LedgerId { get; set; }
    public Guid EntryId { get; set; }
    public Guid PayerMembershipId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaidAtUtc { get; set; } = DateTime.UtcNow;
}
