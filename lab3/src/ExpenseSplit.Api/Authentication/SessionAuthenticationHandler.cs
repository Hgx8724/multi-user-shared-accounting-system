using System.Security.Claims;
using System.Text.Encodings.Web;
using ExpenseSplit.Domain.Identity;
using ExpenseSplit.Infrastructure.Authentication;
using ExpenseSplit.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ExpenseSplit.Api.Authentication;

public static class SessionAuthenticationDefaults
{
    public const string Scheme = "SessionBearer";
}

public sealed class SessionAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    ExpenseSplitDbContext db)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var authorization = Request.Headers.Authorization.ToString();
        const string prefix = "Bearer ";

        if (!authorization.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        var token = authorization[prefix.Length..].Trim();
        if (token.Length is < 32 or > 256)
        {
            return AuthenticateResult.Fail("Invalid session token.");
        }

        var tokenHash = SessionTokenHasher.HashToken(token);
        var now = DateTime.UtcNow;
        var session = await db.AuthSessions
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.SessionTokenHash == tokenHash
                    && x.RevokedAtUtc == null
                    && x.ExpiresAtUtc > now,
                Context.RequestAborted);

        if (session is null)
        {
            return AuthenticateResult.Fail("Session is missing, revoked, or expired.");
        }

        var user = await db.UserAccounts
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == session.UserId && x.Status == AccountStatus.Active,
                Context.RequestAborted);

        if (user is null)
        {
            return AuthenticateResult.Fail("Account is unavailable.");
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim("session_id", session.Id.ToString()),
            new Claim("auth_binding_id", session.AuthBindingId?.ToString() ?? string.Empty)
        };
        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        return AuthenticateResult.Success(ticket);
    }
}
