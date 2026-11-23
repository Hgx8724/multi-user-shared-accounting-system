using ExpenseSplit.Application.Authentication;
using ExpenseSplit.Domain.Identity;
using ExpenseSplit.Infrastructure.Accounts;
using ExpenseSplit.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;

namespace ExpenseSplit.Tests.Persistence;

[Collection(MySqlConstraintCollection.CollectionName)]
[Trait("Category", "Integration")]
public sealed class AccountServiceTests(MySqlConstraintFixture fixture)
{
    [MySqlFact]
    public async Task ChangePassword_RevokesOldSessionsAndOldPassword()
    {
        var username = $"acct_{Guid.NewGuid():N}"[..18];
        const string oldPassword = "AccountPass_123";
        const string newPassword = "AccountPass_456";
        Guid userId;

        await using (var registerContext = fixture.CreateContext())
        {
            var authentication = new AuthenticationService(
                registerContext,
                new Pbkdf2PasswordHasher());
            var registration = await authentication.RegisterAsync(
                username,
                oldPassword,
                CreateMetadata());

            Assert.True(registration.Succeeded);
            userId = registration.Session!.UserId;
        }

        await using (var accountContext = fixture.CreateContext())
        {
            var account = new AccountService(accountContext, new Pbkdf2PasswordHasher());
            var result = await account.ChangePasswordAsync(
                userId,
                oldPassword,
                newPassword,
                CreateMetadata());

            Assert.True(result.Succeeded);
            Assert.All(
                await accountContext.AuthSessions.Where(x => x.UserId == userId).ToListAsync(),
                session => Assert.NotNull(session.RevokedAtUtc));
        }

        await using (var loginContext = fixture.CreateContext())
        {
            var authentication = new AuthenticationService(
                loginContext,
                new Pbkdf2PasswordHasher());

            var oldLogin = await authentication.LoginAsync(username, oldPassword, CreateMetadata());
            var newLogin = await authentication.LoginAsync(username, newPassword, CreateMetadata());

            Assert.False(oldLogin.Succeeded);
            Assert.Equal("invalid_credentials", oldLogin.ErrorCode);
            Assert.True(newLogin.Succeeded);
        }
    }

    [MySqlFact]
    public async Task CloseAccount_ClosesAccountAndRevokesCredentials()
    {
        var username = $"close_{Guid.NewGuid():N}"[..20];
        const string password = "AccountPass_123";
        Guid userId;

        await using (var registerContext = fixture.CreateContext())
        {
            var authentication = new AuthenticationService(
                registerContext,
                new Pbkdf2PasswordHasher());
            var registration = await authentication.RegisterAsync(
                username,
                password,
                CreateMetadata());

            Assert.True(registration.Succeeded);
            userId = registration.Session!.UserId;
        }

        await using (var accountContext = fixture.CreateContext())
        {
            var account = new AccountService(accountContext, new Pbkdf2PasswordHasher());
            var preflight = await account.GetClosurePreflightAsync(userId);
            var result = await account.CloseAccountAsync(
                userId,
                password,
                "注销账号",
                CreateMetadata());

            Assert.True(preflight.CanClose);
            Assert.True(result.Succeeded);
        }

        await using (var verifyContext = fixture.CreateContext())
        {
            var user = await verifyContext.UserAccounts.SingleAsync(x => x.Id == userId);
            var binding = await verifyContext.AuthBindings.SingleAsync(x => x.UserId == userId);

            Assert.Equal(AccountStatus.Closed, user.Status);
            Assert.Equal(AuthBindingStatus.Revoked, binding.Status);
            Assert.Equal(string.Empty, binding.SecretHash);
            Assert.NotNull(binding.UnboundAtUtc);
            Assert.All(
                await verifyContext.AuthSessions.Where(x => x.UserId == userId).ToListAsync(),
                session => Assert.NotNull(session.RevokedAtUtc));
        }
    }

    [MySqlFact]
    public async Task CloseAccount_IsBlockedWhenUserOwnsLedger()
    {
        var username = $"owner_{Guid.NewGuid():N}"[..20];
        const string password = "AccountPass_123";
        Guid userId;

        await using var context = fixture.CreateContext();
        var authentication = new AuthenticationService(context, new Pbkdf2PasswordHasher());
        var registration = await authentication.RegisterAsync(username, password, CreateMetadata());
        Assert.True(registration.Succeeded);
        userId = registration.Session!.UserId;

        context.Ledgers.Add(new ExpenseSplit.Domain.Ledgers.Ledger
        {
            Name = "Closure blocker ledger",
            OwnerUserId = userId
        });
        await context.SaveChangesAsync();

        var account = new AccountService(context, new Pbkdf2PasswordHasher());
        var preflight = await account.GetClosurePreflightAsync(userId);
        var close = await account.CloseAccountAsync(
            userId,
            password,
            "注销账号",
            CreateMetadata());

        Assert.False(preflight.CanClose);
        Assert.Contains(preflight.Blockers, blocker => blocker.Type == "OwnedActiveLedger");
        Assert.False(close.Succeeded);
        Assert.Equal("account_closure_blocked", close.ErrorCode);
    }

    private static AuthRequestMetadata CreateMetadata() =>
        new("127.0.0.1", "ExpenseSplit.Tests", Guid.NewGuid().ToString("N"));
}