using ExpenseSplit.Domain.Identity;
using ExpenseSplit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace ExpenseSplit.Tests.Identity;

public sealed class AuthBindingModelTests
{
    [Fact]
    public void Model_SupportsMultipleVerifiableAuthBindingsPerUser()
    {
        using var context = CreateContext();
        var bindingType = context.Model.FindEntityType(typeof(AuthBinding))!;
        var sessionType = context.Model.FindEntityType(typeof(AuthSession))!;

        Assert.True(bindingType.FindProperty(nameof(AuthBinding.SecretHash))!.IsNullable);
        Assert.Equal(32, bindingType.FindProperty(nameof(AuthBinding.Status))!.GetMaxLength());
        Assert.True(sessionType.FindProperty(nameof(AuthSession.AuthBindingId))!.IsNullable);

        var sessionBindingForeignKey = sessionType.GetForeignKeys()
            .Single(foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(AuthBinding));

        Assert.Equal(DeleteBehavior.Restrict, sessionBindingForeignKey.DeleteBehavior);
    }

    [Fact]
    public void Model_PasswordBindingRequiresSecretHash()
    {
        using var context = CreateContext();
        var model = context.GetService<IDesignTimeModel>().Model;
        var bindingType = model.FindEntityType(typeof(AuthBinding))!;

        Assert.Contains(
            bindingType.GetCheckConstraints(),
            constraint => constraint.Name == "CK_auth_bindings_password_secret");
    }

    [Fact]
    public void Model_HasAuthenticationSecurityEventTable()
    {
        using var context = CreateContext();
        var eventType = context.Model.FindEntityType(typeof(AuthSecurityEvent))!;

        Assert.Equal("auth_security_events", eventType.GetTableName());
        Assert.True(eventType.FindProperty(nameof(AuthSecurityEvent.UserId))!.IsNullable);
        Assert.True(eventType.FindProperty(nameof(AuthSecurityEvent.AuthBindingId))!.IsNullable);
    }

    [Fact]
    public void AccountLifecycleEvents_IncludeRegistration()
    {
        Assert.Contains(
            nameof(AccountLifecycleEventType.Registered),
            Enum.GetNames<AccountLifecycleEventType>());
    }

    private static ExpenseSplitDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ExpenseSplitDbContext>()
            .UseMySQL("Server=localhost;Port=3306;Database=expense_split_test;User=test;Password=test;")
            .Options;

        return new ExpenseSplitDbContext(options);
    }
}
