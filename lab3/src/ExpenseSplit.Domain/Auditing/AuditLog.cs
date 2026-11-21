using ExpenseSplit.Domain.Common;

namespace ExpenseSplit.Domain.Auditing;

public sealed class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LedgerId { get; set; }
    public Guid? ActorUserId { get; set; }
    public LedgerActionType Action { get; set; }
    public string TargetType { get; set; } = string.Empty;
    public Guid? TargetId { get; set; }
    public OperationResult Result { get; set; }
    public string RequestId { get; set; } = string.Empty;
    public string? Details { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
