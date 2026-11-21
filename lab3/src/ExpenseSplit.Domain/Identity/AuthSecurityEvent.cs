using ExpenseSplit.Domain.Common;

namespace ExpenseSplit.Domain.Identity;

public sealed class AuthSecurityEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? UserId { get; set; }
    public Guid? AuthBindingId { get; set; }
    public Guid? ActorUserId { get; set; }
    public AuthSecurityEventType EventType { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public string RequestId { get; set; } = string.Empty;
    public OperationResult Result { get; set; } = OperationResult.Succeeded;
    public string? FailureReason { get; set; }
    public string? PrincipalHash { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? MetadataJson { get; set; }
}
