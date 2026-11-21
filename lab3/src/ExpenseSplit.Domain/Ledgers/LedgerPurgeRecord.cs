namespace ExpenseSplit.Domain.Ledgers;

public sealed class LedgerPurgeRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LedgerIdSnapshot { get; set; }
    public DateTime PurgedAtUtc { get; set; } = DateTime.UtcNow;
    public string PurgedBy { get; set; } = string.Empty;
    public string RequestId { get; set; } = string.Empty;
    public string RetentionPolicyVersion { get; set; } = string.Empty;
    public string DeletedRowCounts { get; set; } = "{}";
    public string Result { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
