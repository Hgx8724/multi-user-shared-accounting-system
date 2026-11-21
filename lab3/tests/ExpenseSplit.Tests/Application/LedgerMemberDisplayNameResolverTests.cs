using ExpenseSplit.Application.Accounts;

namespace ExpenseSplit.Tests.Application;

public sealed class LedgerMemberDisplayNameResolverTests
{
    private readonly LedgerMemberDisplayNameResolver _resolver = new();

    [Fact]
    public void Resolve_PrefersLedgerRemark()
    {
        var source = CreateSource("alice", "Roommate Alice");

        Assert.Equal("Roommate Alice", _resolver.Resolve(source));
    }

    [Fact]
    public void Resolve_FallsBackToUsernameWithoutRemark()
    {
        var source = CreateSource("alice", null);

        Assert.Equal("alice", _resolver.Resolve(source));
    }

    [Fact]
    public void Resolve_UsesOpaqueFallbackWhenUsernameIsMissing()
    {
        var source = CreateSource(string.Empty, null);

        Assert.StartsWith("User ", _resolver.Resolve(source));
    }

    private static LedgerMemberDisplayNameSource CreateSource(
        string username,
        string? ledgerRemark)
    {
        return new LedgerMemberDisplayNameSource(
            Guid.Parse("11111111-2222-3333-4444-555555555555"),
            username,
            ledgerRemark);
    }
}
