using ExpenseSplit.Application.Authentication;
using ExpenseSplit.Infrastructure.Authentication;

namespace ExpenseSplit.Tests.Identity;

public sealed class PasswordSecurityTests
{
    [Fact]
    public void PasswordHasher_HashesAndVerifiesWithoutStoringPlaintext()
    {
        var hasher = new Pbkdf2PasswordHasher();
        const string password = "CorrectHorse_123";

        var hash = hasher.Hash(password);

        Assert.StartsWith("pbkdf2-sha256$", hash);
        Assert.DoesNotContain(password, hash);
        Assert.True(hasher.Verify(password, hash));
        Assert.False(hasher.Verify("wrong-password", hash));
    }

    [Fact]
    public void UsernamePolicy_NormalizesCaseAndWhitespace()
    {
        Assert.Equal("LIN_CHUAN", UsernamePolicy.Normalize("  lin_chuan  "));
        Assert.Null(UsernamePolicy.Validate("lin_chuan"));
        Assert.NotNull(UsernamePolicy.Validate("林川"));
    }

    [Theory]
    [InlineData("", "密码至少需要 8 个字符")]
    [InlineData("1234567", "密码至少需要 8 个字符")]
    public void PasswordPolicy_RequiresMinimumLength(string password, string expectedMessage)
    {
        Assert.Equal(expectedMessage, PasswordPolicy.Validate(password));
    }
}
