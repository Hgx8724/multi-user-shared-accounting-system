namespace ExpenseSplit.Domain.Identity;

public sealed class UserAccount
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Username { get; set; } = string.Empty;
    public string NormalizedUsername { get; set; } = string.Empty;
    public AccountStatus Status { get; set; } = AccountStatus.Active;
    public int FailedLoginCount { get; set; }
    public DateTime? LockoutEndUtc { get; set; }
    public DateTime? DeletionRequestedAtUtc { get; set; }
    public DateTime? ClosedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public long Version { get; set; }

    public bool CanAuthenticate(DateTime utcNow)
    {
        return Status == AccountStatus.Active
            && (LockoutEndUtc is null || LockoutEndUtc <= utcNow);
    }

    public void RequestClosure(DateTime requestedAtUtc)
    {
        EnsureUtc(requestedAtUtc);

        if (Status != AccountStatus.Active)
        {
            throw new InvalidOperationException("Only an active account can request closure.");
        }

        Status = AccountStatus.Closing;
        DeletionRequestedAtUtc = requestedAtUtc;
        UpdatedAtUtc = requestedAtUtc;
        Version++;
    }

    public void CompleteClosure(DateTime completedAtUtc)
    {
        EnsureUtc(completedAtUtc);

        if (Status != AccountStatus.Closing || DeletionRequestedAtUtc is null)
        {
            throw new InvalidOperationException("Account closure has not been requested.");
        }

        Status = AccountStatus.Closed;
        ClosedAtUtc = completedAtUtc;
        FailedLoginCount = 0;
        LockoutEndUtc = null;
        UpdatedAtUtc = completedAtUtc;
        Version++;
    }

    private static void EnsureUtc(DateTime value)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Closure timestamps must use UTC.", nameof(value));
        }
    }
}
