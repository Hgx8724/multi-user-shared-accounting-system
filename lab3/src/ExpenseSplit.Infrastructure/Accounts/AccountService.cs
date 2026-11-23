using System.Text.Json;
using ExpenseSplit.Application.Accounts;
using ExpenseSplit.Application.Authentication;
using ExpenseSplit.Contracts.Accounts;
using ExpenseSplit.Domain.Common;
using ExpenseSplit.Domain.Expenses;
using ExpenseSplit.Domain.Identity;
using ExpenseSplit.Domain.Ledgers;
using ExpenseSplit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ExpenseSplit.Infrastructure.Accounts;

public sealed class AccountService(
    ExpenseSplitDbContext db,
    IPasswordHasher passwordHasher) : IAccountService
{
    public async Task<AccountProfileResult> GetProfileAsync(
        Guid userId,
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        var user = await db.UserAccounts
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);
        var session = await db.AuthSessions
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == sessionId && x.UserId == userId, cancellationToken);
        var binding = await db.AuthBindings
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.UserId == userId
                    && x.AuthType == AuthTypes.Password
                    && x.Status == AuthBindingStatus.Active,
                cancellationToken);

        if (user is null || session is null || binding is null)
        {
            return new AccountProfileResult(false, "account_unavailable", "账号信息不可用", null);
        }

        return new AccountProfileResult(
            true,
            null,
            null,
            new UserProfileResponse(
                user.Id,
                user.Username,
                user.Status.ToString(),
                user.CreatedAtUtc,
                binding.AuthType,
                binding.LastUsedAtUtc,
                session.ExpiresAtUtc));
    }

    public async Task<AccountOperationResult> ChangePasswordAsync(
        Guid userId,
        string currentPassword,
        string newPassword,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(currentPassword))
        {
            errors["currentPassword"] = "请输入当前密码";
        }

        var newPasswordError = PasswordPolicy.Validate(newPassword);
        if (newPasswordError is not null)
        {
            errors["newPassword"] = newPasswordError;
        }
        else if (currentPassword == newPassword)
        {
            errors["newPassword"] = "新密码不能与当前密码相同";
        }

        if (errors.Count > 0)
        {
            return AccountOperationResult.Failure("validation_failed", "请检查密码信息", errors);
        }

        var user = await db.UserAccounts.SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);
        var binding = await db.AuthBindings.SingleOrDefaultAsync(
            x => x.UserId == userId
                && x.AuthType == AuthTypes.Password
                && x.ProviderKey == AuthProviderKeys.Local
                && x.Status == AuthBindingStatus.Active,
            cancellationToken);

        if (user is null || user.Status != AccountStatus.Active || binding?.SecretHash is null)
        {
            return AccountOperationResult.Failure("account_unavailable", "账号当前不可用");
        }

        if (!passwordHasher.Verify(currentPassword, binding.SecretHash))
        {
            db.AuthSecurityEvents.Add(CreateSecurityEvent(
                AuthSecurityEventType.PasswordChanged,
                userId,
                binding.Id,
                metadata,
                DateTime.UtcNow,
                OperationResult.Failed,
                "invalid_current_password"));
            await db.SaveChangesAsync(cancellationToken);
            return AccountOperationResult.Failure(
                "invalid_current_password",
                "当前密码不正确",
                new Dictionary<string, string> { ["currentPassword"] = "当前密码不正确" });
        }

        var now = DateTime.UtcNow;
        binding.SecretHash = passwordHasher.Hash(newPassword);
        binding.Version++;
        binding.LastUsedAtUtc = now;
        user.UpdatedAtUtc = now;
        user.Version++;

        var sessions = await db.AuthSessions
            .Where(x => x.UserId == userId && x.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var session in sessions)
        {
            session.RevokedAtUtc = now;
        }

        db.AuthSecurityEvents.Add(CreateSecurityEvent(
            AuthSecurityEventType.PasswordChanged,
            userId,
            binding.Id,
            metadata,
            now,
            OperationResult.Succeeded));

        await db.SaveChangesAsync(cancellationToken);
        return AccountOperationResult.Success();
    }

    public async Task<AccountOperationResult> LogoutAsync(
        Guid userId,
        Guid sessionId,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var session = await db.AuthSessions.SingleOrDefaultAsync(
            x => x.Id == sessionId && x.UserId == userId,
            cancellationToken);

        if (session is null)
        {
            return AccountOperationResult.Success();
        }

        if (session.RevokedAtUtc is null)
        {
            session.RevokedAtUtc = now;
            db.AuthSecurityEvents.Add(CreateSecurityEvent(
                AuthSecurityEventType.SessionRevoked,
                userId,
                session.AuthBindingId,
                metadata,
                now,
                OperationResult.Succeeded));
            await db.SaveChangesAsync(cancellationToken);
        }

        return AccountOperationResult.Success();
    }

    public async Task<AccountClosurePreflightResponse> GetClosurePreflightAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var blockers = await GetClosureBlockersAsync(userId, cancellationToken);
        return new AccountClosurePreflightResponse(blockers.Count == 0, blockers);
    }

    public async Task<AccountOperationResult> CloseAccountAsync(
        Guid userId,
        string currentPassword,
        string confirmation,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default)
    {
        if (!string.Equals(confirmation.Trim(), "注销账号", StringComparison.Ordinal))
        {
            return AccountOperationResult.Failure(
                "confirmation_mismatch",
                "请输入完整的注销确认短语",
                new Dictionary<string, string> { ["confirmation"] = "请输入“注销账号”" });
        }

        if (string.IsNullOrWhiteSpace(currentPassword))
        {
            return AccountOperationResult.Failure(
                "validation_failed",
                "请输入当前密码",
                new Dictionary<string, string> { ["currentPassword"] = "请输入当前密码" });
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var user = await db.UserAccounts
            .FromSqlInterpolated(
                $"SELECT * FROM `user_accounts` WHERE `Id` = {userId.ToString()} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);

        if (user is null || user.Status != AccountStatus.Active)
        {
            return AccountOperationResult.Failure("account_unavailable", "账号当前不可用");
        }

        var binding = await db.AuthBindings.SingleOrDefaultAsync(
            x => x.UserId == userId
                && x.AuthType == AuthTypes.Password
                && x.ProviderKey == AuthProviderKeys.Local
                && x.Status == AuthBindingStatus.Active,
            cancellationToken);

        if (binding?.SecretHash is null || !passwordHasher.Verify(currentPassword, binding.SecretHash))
        {
            return AccountOperationResult.Failure(
                "invalid_current_password",
                "当前密码不正确",
                new Dictionary<string, string> { ["currentPassword"] = "当前密码不正确" });
        }

        var blockers = await GetClosureBlockersAsync(userId, cancellationToken);
        if (blockers.Count > 0)
        {
            return AccountOperationResult.Failure(
                "account_closure_blocked",
                string.Join("；", blockers.Select(x => x.Message)));
        }

        var now = DateTime.UtcNow;
        var sessions = await db.AuthSessions
            .Where(x => x.UserId == userId && x.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var session in sessions)
        {
            session.RevokedAtUtc = now;
        }

        var bindings = await db.AuthBindings
            .Where(x => x.UserId == userId && x.Status != AuthBindingStatus.Revoked)
            .ToListAsync(cancellationToken);
        foreach (var item in bindings)
        {
            item.Status = AuthBindingStatus.Revoked;
            item.UnboundAtUtc = now;
            item.UnboundByUserId = userId;
            item.SecretHash = string.Empty;
            item.Version++;
        }

        user.RequestClosure(now);
        db.AccountLifecycleEvents.Add(CreateLifecycleEvent(
            user.Id,
            AccountLifecycleEventType.ClosureRequested,
            metadata.RequestId,
            now));
        user.CompleteClosure(now);
        db.AccountLifecycleEvents.Add(CreateLifecycleEvent(
            user.Id,
            AccountLifecycleEventType.ClosureCompleted,
            metadata.RequestId,
            now));

        db.AuthSecurityEvents.Add(CreateSecurityEvent(
            AuthSecurityEventType.AccountClosed,
            userId,
            binding.Id,
            metadata,
            now,
            OperationResult.Succeeded));

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return AccountOperationResult.Success();
    }

    private async Task<List<AccountClosureBlockerResponse>> GetClosureBlockersAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var blockers = new List<AccountClosureBlockerResponse>();
        var ownedLedgers = await db.Ledgers
            .AsNoTracking()
            .Where(x => x.OwnerUserId == userId
                && (x.Status == LedgerStatus.Active
                    || x.Status == LedgerStatus.Archived
                    || x.Status == LedgerStatus.PendingDeletion))
            .ToListAsync(cancellationToken);

        var ownedLedgerIds = ownedLedgers.Select(x => x.Id).ToList();
        var unsettledLedgerIds = ownedLedgerIds.Count == 0
            ? []
            : await db.ExpenseEntries
                .AsNoTracking()
                .Where(x => ownedLedgerIds.Contains(x.LedgerId)
                    && (x.Status == EntryStatus.Active || x.Status == EntryStatus.Pending))
                .Select(x => x.LedgerId)
                .Distinct()
                .ToListAsync(cancellationToken);

        var blockedLedgerIds = new HashSet<Guid>();
        foreach (var ledger in ownedLedgers)
        {
            var type = ledger.Status switch
            {
                LedgerStatus.Active => "OwnedActiveLedger",
                LedgerStatus.PendingDeletion => "OwnedPendingDeletionLedger",
                LedgerStatus.Archived when unsettledLedgerIds.Contains(ledger.Id) => "ArchivedLedgerWithUnsettledEntries",
                _ => null
            };

            if (type is null)
            {
                continue;
            }

            blockedLedgerIds.Add(ledger.Id);
            blockers.Add(new AccountClosureBlockerResponse(
                type,
                $"你仍是账本“{ledger.Name}”的所有者或该账本仍有未结清条目",
                ledger.Id,
                ledger.Name));
        }

        var activeMemberships = await db.LedgerMemberships
            .AsNoTracking()
            .Where(x => x.UserId == userId && x.Status == MembershipStatus.Active)
            .Join(
                db.Ledgers.AsNoTracking(),
                membership => membership.LedgerId,
                ledger => ledger.Id,
                (membership, ledger) => new { ledger.Id, ledger.Name })
            .ToListAsync(cancellationToken);

        foreach (var membership in activeMemberships.Where(x => !blockedLedgerIds.Contains(x.Id)))
        {
            blockers.Add(new AccountClosureBlockerResponse(
                "ActiveLedgerMembership",
                $"你仍有效加入账本“{membership.Name}”，请先退出或移除成员关系",
                membership.Id,
                membership.Name));
        }

        return blockers;
    }

    private static AccountLifecycleEvent CreateLifecycleEvent(
        Guid userId,
        AccountLifecycleEventType eventType,
        string requestId,
        DateTime occurredAtUtc) =>
        new()
        {
            UserId = userId,
            ActorUserId = userId,
            EventType = eventType,
            OccurredAtUtc = occurredAtUtc,
            RequestId = NormalizeRequestId(requestId),
            Result = OperationResult.Succeeded,
            Details = JsonSerializer.Serialize(new { source = "account-center" })
        };

    private static AuthSecurityEvent CreateSecurityEvent(
        AuthSecurityEventType eventType,
        Guid userId,
        Guid? authBindingId,
        AuthRequestMetadata metadata,
        DateTime occurredAtUtc,
        OperationResult result,
        string? failureReason = null) =>
        new()
        {
            UserId = userId,
            AuthBindingId = authBindingId,
            ActorUserId = userId,
            EventType = eventType,
            OccurredAtUtc = occurredAtUtc,
            RequestId = NormalizeRequestId(metadata.RequestId),
            Result = result,
            FailureReason = Truncate(failureReason, 128),
            IpAddress = Truncate(metadata.IpAddress, 45),
            UserAgent = Truncate(metadata.UserAgent, 512)
        };

    private static string NormalizeRequestId(string? requestId)
    {
        var value = string.IsNullOrWhiteSpace(requestId)
            ? Guid.NewGuid().ToString("N")
            : requestId.Trim();

        return value.Length <= 64 ? value : value[..64];
    }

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
