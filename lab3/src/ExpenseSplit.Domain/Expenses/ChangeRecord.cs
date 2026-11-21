namespace ExpenseSplit.Domain.Expenses;

public sealed class ChangeRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LedgerId { get; set; }
    public Guid EntryId { get; set; }
    public long ChangeNo { get; set; }
    public Guid OperatorUserId { get; set; }
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
    public string BeforeSnapshot { get; set; } = "{}";
    public string AfterSnapshot { get; set; } = "{}";
}
