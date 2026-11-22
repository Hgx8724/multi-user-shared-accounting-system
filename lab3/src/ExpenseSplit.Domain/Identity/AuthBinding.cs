namespace ExpenseSplit.Domain.Identity;

public sealed class AuthBinding
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string AuthType { get; set; } = string.Empty;
    public string ProviderKey { get; set; } = AuthProviderKeys.Local;
    public string ExternalSubject { get; set; } = string.Empty;
    public string? SecretHash { get; set; }
    public AuthBindingStatus Status { get; set; } = AuthBindingStatus.PendingVerification;
    public DateTime BoundAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? VerifiedAtUtc { get; set; }
    public DateTime? UnboundAtUtc { get; set; }
    public Guid? UnboundByUserId { get; set; }
    public DateTime? LastUsedAtUtc { get; set; }
    public string? MetadataJson { get; set; }
    public long Version { get; set; }
}
