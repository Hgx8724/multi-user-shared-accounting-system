namespace ExpenseSplit.Application.Accounts;

public sealed class LedgerMemberDisplayNameResolver : ILedgerMemberDisplayNameResolver
{
    public string Resolve(LedgerMemberDisplayNameSource source)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (!string.IsNullOrWhiteSpace(source.LedgerRemark))
        {
            return source.LedgerRemark.Trim();
        }

        if (!string.IsNullOrWhiteSpace(source.Username))
        {
            return source.Username.Trim();
        }

        return $"User {GetShortId(source.UserId)}";
    }

    private static string GetShortId(Guid userId)
    {
        return userId == Guid.Empty
            ? "unknown"
            : userId.ToString("N")[..8];
    }
}
