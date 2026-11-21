using ExpenseSplit.Domain.Common;

namespace ExpenseSplit.Domain.Identity;

public sealed class AccountLifecycleEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public Guid? ActorUserId { get; set; }
    public AccountLifecycleEventType EventType { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public string RequestId { get; set; } = string.Empty;
    public OperationResult Result { get; set; } = OperationResult.Succeeded;
    public string? Details { get; set; }
}
