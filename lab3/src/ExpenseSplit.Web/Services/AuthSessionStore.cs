using ExpenseSplit.Contracts.Authentication;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace ExpenseSplit.Web.Services;

public sealed class AuthSessionStore(ProtectedSessionStorage storage)
{
    private const string StorageKey = "expense_split.auth_session";

    public async Task SaveAsync(AuthSessionResponse response)
    {
        await storage.SetAsync(StorageKey, new StoredAuthSession(
            response.UserId,
            response.Username,
            response.SessionToken,
            response.ExpiresAtUtc));
    }

    public async Task<StoredAuthSession?> GetAsync()
    {
        try
        {
            var result = await storage.GetAsync<StoredAuthSession>(StorageKey);
            if (result.Success
                && result.Value is { } session
                && session.ExpiresAtUtc > DateTime.UtcNow)
            {
                return session;
            }

            await storage.DeleteAsync(StorageKey);
            return null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public async Task ClearAsync()
    {
        await storage.DeleteAsync(StorageKey);
    }
}

public sealed record StoredAuthSession(
    Guid UserId,
    string Username,
    string SessionToken,
    DateTime ExpiresAtUtc);
