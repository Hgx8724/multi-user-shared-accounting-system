using ExpenseSplit.Domain.Identity;

namespace ExpenseSplit.Tests.Identity;

public sealed class UserAccountTests
{
    [Fact]
    public void RequestClosure_MovesActiveAccountToClosing()
    {
        var account = new UserAccount();
        var requestedAt = new DateTime(2026, 11, 14, 8, 0, 0, DateTimeKind.Utc);

        account.RequestClosure(requestedAt);

        Assert.Equal(AccountStatus.Closing, account.Status);
        Assert.Equal(requestedAt, account.DeletionRequestedAtUtc);
        Assert.Equal(requestedAt, account.UpdatedAtUtc);
        Assert.Equal(1, account.Version);
        Assert.False(account.CanAuthenticate(requestedAt));
    }

    [Fact]
    public void CompleteClosure_SetsClosedState()
    {
        var account = new UserAccount();
        var requestedAt = new DateTime(2026, 11, 14, 8, 0, 0, DateTimeKind.Utc);
        var completedAt = requestedAt.AddMinutes(5);

        account.RequestClosure(requestedAt);
        account.CompleteClosure(completedAt);

        Assert.Equal(AccountStatus.Closed, account.Status);
        Assert.Equal(completedAt, account.ClosedAtUtc);
        Assert.Equal(2, account.Version);
        Assert.False(account.CanAuthenticate(completedAt));
    }

    [Fact]
    public void CanAuthenticate_RequiresActiveStatus()
    {
        var account = new UserAccount();
        var now = new DateTime(2026, 11, 14, 8, 0, 0, DateTimeKind.Utc);

        Assert.True(account.CanAuthenticate(now));

        account.Status = AccountStatus.Disabled;

        Assert.False(account.CanAuthenticate(now));
    }
}
