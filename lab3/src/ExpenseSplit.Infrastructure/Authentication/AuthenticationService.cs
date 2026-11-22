using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ExpenseSplit.Application.Authentication;
using ExpenseSplit.Contracts.Authentication;
using ExpenseSplit.Domain.Common;
using ExpenseSplit.Domain.Identity;
using ExpenseSplit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ExpenseSplit.Infrastructure.Authentication;

public sealed class AuthenticationService(
    ExpenseSplitDbContext db,
    IPasswordHasher passwordHasher) : IAuthenticationService
{
    private const int MaximumFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromDays(30);

    public async Task<AuthServiceResult> RegisterAsync(
        string username,
        string password,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default)
    {
        var fieldErrors = ValidateRegistration(username, password);
        if (fieldErrors.Count > 0)
        {
            return AuthServiceResult.Failure(
                "validation_failed",
                "请检查注册信息",
                fieldErrors);
        }

        var displayName = username.Trim();
        var normalizedUsername = UsernamePolicy.Normalize(username);
        var usernameExists = await db.UserAccounts
            .AnyAsync(x => x.NormalizedUsername == normalizedUsername, cancellationToken);

        if (usernameExists)
        {
            return DuplicateUsername();
        }

        var now = DateTime.UtcNow;
        var user = new UserAccount
        {
            Username = displayName,
            NormalizedUsername = normalizedUsername,
            Status = AccountStatus.Active,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            Version = 1
        };

        var binding = new AuthBinding
        {
            UserId = user.Id,
            AuthType = AuthTypes.Password,
            ProviderKey = AuthProviderKeys.Local,
            ExternalSubject = normalizedUsername,
            SecretHash = passwordHasher.Hash(password),
            Status = AuthBindingStatus.Active,
            BoundAtUtc = now,
            VerifiedAtUtc = now,
            Version = 1
        };

        var (session, sessionToken) = CreateSession(user, binding, metadata, now);

        db.AddRange(
            user,
            binding,
            session,
            new AccountLifecycleEvent
            {
                UserId = user.Id,
                ActorUserId = user.Id,
                EventType = AccountLifecycleEventType.Registered,
                OccurredAtUtc = now,
                RequestId = NormalizeRequestId(metadata.RequestId),
                Result = OperationResult.Succeeded,
                Details = JsonSerializer.Serialize(new { authType = AuthTypes.Password })
            },
            CreateSecurityEvent(
                AuthSecurityEventType.BindingVerified,
                user.Id,
                binding.Id,
                metadata,
                now,
                OperationResult.Succeeded));

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return DuplicateUsername();
        }

        return AuthServiceResult.Success(ToResponse(user, sessionToken, session.ExpiresAtUtc));
    }

    public async Task<AuthServiceResult> LoginAsync(
        string username,
        string password,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default)
    {
        var fieldErrors = ValidateLogin(username, password);
        if (fieldErrors.Count > 0)
        {
            return AuthServiceResult.Failure(
                "validation_failed",
                "请输入用户名和密码",
                fieldErrors);
        }

        var normalizedUsername = UsernamePolicy.Normalize(username);
        var user = await db.UserAccounts.SingleOrDefaultAsync(
            x => x.NormalizedUsername == normalizedUsername,
            cancellationToken);
        var now = DateTime.UtcNow;

        if (user is null)
        {
            db.AuthSecurityEvents.Add(CreateSecurityEvent(
                AuthSecurityEventType.LoginFailed,
                null,
                null,
                metadata,
                now,
                OperationResult.Failed,
                "invalid_credentials",
                normalizedUsername));
            await db.SaveChangesAsync(cancellationToken);
            return InvalidCredentials();
        }

        if (user.Status != AccountStatus.Active)
        {
            db.AuthSecurityEvents.Add(CreateSecurityEvent(
                AuthSecurityEventType.LoginFailed,
                user.Id,
                null,
                metadata,
                now,
                OperationResult.Denied,
                "account_unavailable",
                normalizedUsername));
            await db.SaveChangesAsync(cancellationToken);
            return AuthServiceResult.Failure("account_unavailable", "该账号当前无法登录");
        }

        if (user.LockoutEndUtc > now)
        {
            db.AuthSecurityEvents.Add(CreateSecurityEvent(
                AuthSecurityEventType.LoginFailed,
                user.Id,
                null,
                metadata,
                now,
                OperationResult.Denied,
                "account_locked",
                normalizedUsername));
            await db.SaveChangesAsync(cancellationToken);
            return AccountLocked(user.LockoutEndUtc.Value);
        }

        var binding = await db.AuthBindings.SingleOrDefaultAsync(
            x => x.UserId == user.Id
                && x.AuthType == AuthTypes.Password
                && x.ProviderKey == AuthProviderKeys.Local
                && x.Status == AuthBindingStatus.Active,
            cancellationToken);

        if (binding?.SecretHash is null || !passwordHasher.Verify(password, binding.SecretHash))
        {
            user.FailedLoginCount++;
            user.UpdatedAtUtc = now;
            user.Version++;

            if (user.FailedLoginCount >= MaximumFailedAttempts)
            {
                user.LockoutEndUtc = now.Add(LockoutDuration);
            }

            db.AuthSecurityEvents.Add(CreateSecurityEvent(
                AuthSecurityEventType.LoginFailed,
                user.Id,
                binding?.Id,
                metadata,
                now,
                OperationResult.Failed,
                user.LockoutEndUtc > now ? "account_locked" : "invalid_credentials",
                normalizedUsername));

            await db.SaveChangesAsync(cancellationToken);

            return user.LockoutEndUtc > now
                ? AccountLocked(user.LockoutEndUtc.Value)
                : InvalidCredentials();
        }

        user.FailedLoginCount = 0;
        user.LockoutEndUtc = null;
        user.UpdatedAtUtc = now;
        user.Version++;

        binding.LastUsedAtUtc = now;
        binding.Version++;

        var (session, sessionToken) = CreateSession(user, binding, metadata, now);
        db.AuthSessions.Add(session);
        db.AuthSecurityEvents.Add(CreateSecurityEvent(
            AuthSecurityEventType.LoginSucceeded,
            user.Id,
            binding.Id,
            metadata,
            now,
            OperationResult.Succeeded,
            principal: normalizedUsername));

        await db.SaveChangesAsync(cancellationToken);

        return AuthServiceResult.Success(ToResponse(user, sessionToken, session.ExpiresAtUtc));
    }

    private static Dictionary<string, string> ValidateRegistration(string username, string password)
    {
        var errors = ValidateLogin(username, password);

        if (!errors.ContainsKey("password"))
        {
            var passwordError = PasswordPolicy.Validate(password);
            if (passwordError is not null)
            {
                errors["password"] = passwordError;
            }
        }

        return errors;
    }

    private static Dictionary<string, string> ValidateLogin(string username, string password)
    {
        var errors = new Dictionary<string, string>();

        if (string.IsNullOrWhiteSpace(username))
        {
            errors["username"] = "请输入用户名";
        }
        else
        {
            var usernameError = UsernamePolicy.Validate(username);
            if (usernameError is not null)
            {
                errors["username"] = usernameError;
            }
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            errors["password"] = "请输入密码";
        }

        return errors;
    }

    private static (AuthSession Session, string Token) CreateSession(
        UserAccount user,
        AuthBinding binding,
        AuthRequestMetadata metadata,
        DateTime now)
    {
        var token = Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var session = new AuthSession
        {
            UserId = user.Id,
            AuthBindingId = binding.Id,
            RefreshTokenHash = Sha256Hex(token),
            CreatedAtUtc = now,
            ExpiresAtUtc = now.Add(SessionLifetime),
            CreatedByIp = Truncate(metadata.IpAddress, 45),
            UserAgent = Truncate(metadata.UserAgent, 512)
        };

        return (session, token);
    }

    private static AuthSecurityEvent CreateSecurityEvent(
        AuthSecurityEventType eventType,
        Guid? userId,
        Guid? authBindingId,
        AuthRequestMetadata metadata,
        DateTime occurredAtUtc,
        OperationResult result,
        string? failureReason = null,
        string? principal = null)
    {
        return new AuthSecurityEvent
        {
            UserId = userId,
            AuthBindingId = authBindingId,
            ActorUserId = userId,
            EventType = eventType,
            OccurredAtUtc = occurredAtUtc,
            RequestId = NormalizeRequestId(metadata.RequestId),
            Result = result,
            FailureReason = Truncate(failureReason, 128),
            PrincipalHash = principal is null ? null : Sha256Hex(principal),
            IpAddress = Truncate(metadata.IpAddress, 45),
            UserAgent = Truncate(metadata.UserAgent, 512)
        };
    }

    private static AuthSessionResponse ToResponse(UserAccount user, string token, DateTime expiresAtUtc) =>
        new(user.Id, user.Username, token, expiresAtUtc);

    private static AuthServiceResult DuplicateUsername() =>
        AuthServiceResult.Failure(
            "username_taken",
            "该用户名已被使用",
            new Dictionary<string, string> { ["username"] = "该用户名已被使用" });

    private static AuthServiceResult InvalidCredentials() =>
        AuthServiceResult.Failure("invalid_credentials", "用户名或密码不正确");

    private static AuthServiceResult AccountLocked(DateTime lockoutEndUtc) =>
        AuthServiceResult.Failure(
            "account_locked",
            $"登录尝试过多，请在 {lockoutEndUtc.ToLocalTime():HH:mm} 后重试");

    private static string NormalizeRequestId(string requestId)
    {
        var value = string.IsNullOrWhiteSpace(requestId)
            ? Guid.NewGuid().ToString("N")
            : requestId.Trim();

        return value.Length <= 64 ? value : value[..64];
    }

    private static string Sha256Hex(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static string Base64UrlEncode(byte[] value) =>
        Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string? Truncate(string? value, int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= maximumLength ? trimmed : trimmed[..maximumLength];
    }
}
