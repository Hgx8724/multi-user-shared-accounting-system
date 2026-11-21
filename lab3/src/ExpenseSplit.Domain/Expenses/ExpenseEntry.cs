namespace ExpenseSplit.Domain.Expenses;

public sealed class ExpenseEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LedgerId { get; set; }
    public Guid CreatorMembershipId { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public DateTime OccurredAtUtc { get; set; }
    public PresetCategory Category { get; set; }
    public decimal Amount { get; set; }
    public string? Remark { get; set; }
    public EntryStatus Status { get; set; } = EntryStatus.Draft;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime LastModifiedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? CorrectionOfEntryId { get; set; }
    public long Version { get; set; }
}
