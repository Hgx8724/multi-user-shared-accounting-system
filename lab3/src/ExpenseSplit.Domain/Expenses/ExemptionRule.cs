using ExpenseSplit.Domain.Common;

namespace ExpenseSplit.Domain.Expenses;

public sealed class ExemptionRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LedgerId { get; set; }
    public Guid? TargetEntryId { get; set; }
    public string? TargetField { get; set; }
    public LedgerActionType TargetAction { get; set; }
    public bool Enabled { get; set; } = true;
    public Guid CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public long Version { get; set; }
}
