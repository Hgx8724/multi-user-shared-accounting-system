using ExpenseSplit.Application.Authentication;
using ExpenseSplit.Domain.Identity;
using ExpenseSplit.Infrastructure.Accounts;
using ExpenseSplit.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;

namespace ExpenseSplit.Tests.Persistence;

[Collection(MySqlConstraintCollection.CollectionName)]
[Trait("Category", "Integration")]
public sealed class AuthenticationServiceTests(MySqlConstraintFixture fixture)
{
    [MySqlFact]
    public async Task RegisterAndLogin_PersistPasswordBindingAndSession()
    {
        var username = $"auth_{Guid.NewGuid():N}"[..18];
        const string password = "CorrectHorse_123";

        await using (var registerContext = fixture.CreateContext())
        {
            var service = new AuthenticationService(
                registerContext,
                new Pbkdf2PasswordHasher());

            var registration = await service.RegisterAsync(
                username,
                password,
                CreateMetadata());

            Assert.True(registration.Succeeded);
            Assert.NotNull(registration.Session);
        }

        await using (var verifyContext = fixture.CreateContext())
        {
            var user = await verifyContext.UserAccounts.SingleAsync(
                x => x.NormalizedUsername == UsernamePolicy.Normalize(username));
            var binding = await verifyContext.AuthBindings.SingleAsync(
                x => x.UserId == user.Id);

            Assert.Equal(AuthTypes.Password, binding.AuthType);
            Assert.NotEqual(password, binding.SecretHash);
            Assert.StartsWith("pbkdf2-sha256$", binding.SecretHash);
            Assert.Single(await verifyContext.AuthSessions
                .Where(x => x.UserId == user.Id)
                .ToListAsync());
        }

        await using (var loginContext = fixture.CreateContext())
        {
            var service = new AuthenticationService(
                loginContext,
                new Pbkdf2PasswordHasher());

            var login = await service.LoginAsync(username, password, CreateMetadata());
            var invalidLogin = await service.LoginAsync(username, "wrong-password", CreateMetadata());

            Assert.True(login.Succeeded);
            Assert.NotNull(login.Session);
            Assert.False(invalidLogin.Succeeded);
            Assert.Equal("invalid_credentials", invalidLogin.ErrorCode);
        }
    }

    [MySqlFact]
    public async Task Register_RejectsDuplicateUsernameIgnoringCase()
    {
        var username = $"dup_{Guid.NewGuid():N}"[..18];
        const string password = "CorrectHorse_123";

        await using var context = fixture.CreateContext();
        var service = new AuthenticationService(context, new Pbkdf2PasswordHasher());

        var first = await service.RegisterAsync(username, password, CreateMetadata());
        var duplicate = await service.RegisterAsync(username.ToUpperInvariant(), password, CreateMetadata());

        Assert.True(first.Succeeded);
        Assert.False(duplicate.Succeeded);
        Assert.Equal("username_taken", duplicate.ErrorCode);
    }

    [MySqlFact]
    public async Task Register_AllowsUsernameReuseAfterClosureWithNewAccountId()
    {
        var username = $"reuse_{Guid.NewGuid():N}"[..20];
        const string oldPassword = "OldAccountPass_123";
        const string newPassword = "NewAccountPass_456";
        Guid oldUserId;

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
            oldUserId = registration.Session!.UserId;
        }

        await using (var closeContext = fixture.CreateContext())
        {
            var account = new AccountService(closeContext, new Pbkdf2PasswordHasher());
            var close = await account.CloseAccountAsync(
                oldUserId,
                oldPassword,
                "注销账号",
                CreateMetadata());

            Assert.True(close.Succeeded);
        }

        Guid newUserId;
        await using (var newRegisterContext = fixture.CreateContext())
        {
            var authentication = new AuthenticationService(
                newRegisterContext,
                new Pbkdf2PasswordHasher());
            var registration = await authentication.RegisterAsync(
                username.ToUpperInvariant(),
                newPassword,
                CreateMetadata());

            Assert.True(registration.Succeeded);
            newUserId = registration.Session!.UserId;
        }

        await using var verifyContext = fixture.CreateContext();
        var oldUser = await verifyContext.UserAccounts.SingleAsync(x => x.Id == oldUserId);
        var newUser = await verifyContext.UserAccounts.SingleAsync(x => x.Id == newUserId);
        var authenticationService = new AuthenticationService(
            verifyContext,
            new Pbkdf2PasswordHasher());
        var oldPasswordLogin = await authenticationService.LoginAsync(
            username,
            oldPassword,
            CreateMetadata());
        var newPasswordLogin = await authenticationService.LoginAsync(
            username,
            newPassword,
            CreateMetadata());

        Assert.NotEqual(oldUser.Id, newUser.Id);
        Assert.Equal(AccountStatus.Closed, oldUser.Status);
        Assert.Equal(AccountStatus.Active, newUser.Status);
        Assert.False(oldPasswordLogin.Succeeded);
        Assert.Equal("invalid_credentials", oldPasswordLogin.ErrorCode);
        Assert.True(newPasswordLogin.Succeeded);
        Assert.Equal(newUserId, newPasswordLogin.Session!.UserId);
    }

    private static AuthRequestMetadata CreateMetadata() =>
        new("127.0.0.1", "ExpenseSplit.Tests", Guid.NewGuid().ToString("N"));
}
