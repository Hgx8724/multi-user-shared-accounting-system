using System.Runtime.CompilerServices;
using System.Text.Json;
using ExpenseSplit.Application.Authentication;
using ExpenseSplit.Application.Ledgers;
using ExpenseSplit.Contracts.Ledgers;
using ExpenseSplit.Domain.Auditing;
using ExpenseSplit.Domain.Common;
using ExpenseSplit.Domain.Identity;
using ExpenseSplit.Domain.Ledgers;
using ExpenseSplit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ExpenseSplit.Infrastructure.Ledgers;

public sealed class LedgerMemberService(
    ExpenseSplitDbContext db,
    ILedgerWriteLock ledgerWriteLock) : ILedgerMemberService
{
    public async Task<LedgerServiceResult<IReadOnlyList<LedgerMemberResponse>>> ListMembersAsync(
        Guid ledgerId,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        var actorRole = await db.LedgerMemberships
            .AsNoTracking()
            .Where(x => x.LedgerId == ledgerId
                && x.UserId == actorUserId
                && x.Status == MembershipStatus.Active)
            .Select(x => (LedgerRole?)x.Role)
            .SingleOrDefaultAsync(cancellationToken);
        var ledgerStatus = await db.Ledgers
            .AsNoTracking()
            .Where(x => x.Id == ledgerId)
            .Select(x => (LedgerStatus?)x.Status)
            .SingleOrDefaultAsync(cancellationToken);
        var ledgerIsVisible = ledgerStatus is LedgerStatus.Active or LedgerStatus.Archived
            || (ledgerStatus == LedgerStatus.PendingDeletion && actorRole == LedgerRole.Owner);
        if (actorRole is null || !ledgerIsVisible)
        {
            return Failure<IReadOnlyList<LedgerMemberResponse>>("ledger_not_found", "账本不存在或无权访问");
        }

        var memberRows = await db.LedgerMemberships
            .AsNoTracking()
            .Where(x => x.LedgerId == ledgerId && x.Status == MembershipStatus.Active)
            .Join(db.UserAccounts.AsNoTracking(),
                membership => membership.UserId,
                user => user.Id,
                (membership, user) => new
                {
                    MembershipId = membership.Id,
                    UserId = user.Id,
                    user.Username,
                    membership.Remark,
                    membership.Role,
                    membership.JoinedAtUtc
                })
            .OrderBy(x => x.Role)
            .ThenBy(x => x.Username)
            .ToListAsync(cancellationToken);
        var members = memberRows.Select(x => new LedgerMemberResponse(
            x.MembershipId,
            x.UserId,
            x.Username,
            x.Remark,
            x.Role.ToString(),
            new DateTimeOffset(DateTime.SpecifyKind(x.JoinedAtUtc, DateTimeKind.Utc)))).ToArray();

        return LedgerServiceResult<IReadOnlyList<LedgerMemberResponse>>.Success(members);
    }

    public async Task<LedgerServiceResult<IAsyncEnumerable<LedgerMemberCandidateResponse>>> SearchCandidatesAsync(
        Guid ledgerId,
        Guid actorUserId,
        string query,
        CancellationToken cancellationToken = default)
    {
        var normalizedQuery = NormalizeUsername(query);
        if (normalizedQuery.Length is < 2 or > 32)
        {
            return Failure<IAsyncEnumerable<LedgerMemberCandidateResponse>>(
                "validation_failed", "用户名搜索需为 2 至 32 个字符");
        }

        var permission = await RequireOwnerAsync(ledgerId, actorUserId, cancellationToken);
        if (permission is not null)
        {
            return Failure<IAsyncEnumerable<LedgerMemberCandidateResponse>>(
                permission.ErrorCode!, permission.ErrorMessage!);
        }

        var candidates = db.UserAccounts
            .AsNoTracking()
            .Where(user => user.Status == AccountStatus.Active
                && user.Id != actorUserId
                && user.NormalizedUsername.Contains(normalizedQuery)
                && !db.LedgerMemberships.Any(membership => membership.LedgerId == ledgerId
                    && membership.UserId == user.Id
                    && membership.Status == MembershipStatus.Active))
            .OrderBy(user => user.NormalizedUsername)
            .Select(user => new LedgerMemberCandidateResponse(user.Id, user.Username))
            .Take(20)
            .AsAsyncEnumerable();

        return LedgerServiceResult<IAsyncEnumerable<LedgerMemberCandidateResponse>>.Success(
            EnumerateCandidatesAsync(candidates, cancellationToken));
    }

    public async Task<LedgerServiceResult<LedgerMemberResponse>> InviteAsync(
        Guid ledgerId,
        Guid actorUserId,
        string username,
        string role,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default)
    {
        var normalizedUsername = NormalizeUsername(username);
        var parsedRole = ParseAssignableRole(role);
        if (normalizedUsername.Length is < 1 or > 32 || parsedRole is null)
        {
            return Failure<LedgerMemberResponse>("validation_failed", "请检查用户名和成员角色");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await LockActiveLedgerAsync(ledgerId, cancellationToken))
        {
            return Failure<LedgerMemberResponse>("ledger_not_found", "账本不存在或不可用");
        }

        var actor = await GetActiveMembershipAsync(ledgerId, actorUserId, cancellationToken);
        if (actor?.Role != LedgerRole.Owner || !CanInvite(parsedRole.Value))
        {
            return Failure<LedgerMemberResponse>("forbidden", "只有所有者可以邀请成员");
        }

        var invitedUser = await db.UserAccounts
            .SingleOrDefaultAsync(x => x.NormalizedUsername == normalizedUsername
                && x.Status == AccountStatus.Active,
                cancellationToken);
        if (invitedUser is null)
        {
            return Failure<LedgerMemberResponse>("user_not_found", "未找到匹配的活跃用户");
        }

        var existingMembership = await db.LedgerMemberships
            .AnyAsync(x => x.LedgerId == ledgerId
                && x.UserId == invitedUser.Id
                && x.Status == MembershipStatus.Active,
                cancellationToken);
        if (existingMembership)
        {
            return Failure<LedgerMemberResponse>("already_member", "该用户已是账本成员");
        }

        var now = DateTime.UtcNow;
        var membership = new LedgerMembership
        {
            LedgerId = ledgerId,
            UserId = invitedUser.Id,
            Role = parsedRole.Value,
            Status = MembershipStatus.Active,
            JoinedAtUtc = now,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.LedgerMemberships.Add(membership);
        db.Notifications.Add(new Notification
        {
            RecipientUserId = invitedUser.Id,
            LedgerId = ledgerId,
            Type = NotificationType.LedgerMemberInvited,
            Content = $"你已被邀请加入账本，当前角色：{RoleLabel(parsedRole.Value)}。",
            CreatedAtUtc = now
        });
        AddAudit(ledgerId, actorUserId, LedgerActionType.ManageMembers, "LedgerMembership", membership.Id,
            new { targetUserId = invitedUser.Id, role = parsedRole.Value.ToString(), action = "Invited" }, metadata, now);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return LedgerServiceResult<LedgerMemberResponse>.Success(ToResponse(membership, invitedUser));
    }

    public async Task<LedgerServiceResult<bool>> ChangeRoleAsync(
        Guid ledgerId,
        Guid membershipId,
        Guid actorUserId,
        string role,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default)
    {
        var parsedRole = ParseAssignableRole(role);
        if (parsedRole is null)
        {
            return Failure<bool>("validation_failed", "无效的成员角色");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await LockActiveLedgerAsync(ledgerId, cancellationToken))
        {
            return Failure<bool>("ledger_not_found", "账本不存在或不可用");
        }

        var actor = await GetActiveMembershipAsync(ledgerId, actorUserId, cancellationToken);
        var target = await db.LedgerMemberships
            .SingleOrDefaultAsync(x => x.LedgerId == ledgerId
                && x.Id == membershipId
                && x.Status == MembershipStatus.Active,
                cancellationToken);
        if (actor?.Role != LedgerRole.Owner || target is null)
        {
            return Failure<bool>(actor?.Role == LedgerRole.Owner ? "member_not_found" : "forbidden",
                actor?.Role == LedgerRole.Owner ? "成员不存在" : "只有所有者可以管理成员角色");
        }

        if (target.UserId == actorUserId || target.Role == LedgerRole.Owner)
        {
            return Failure<bool>("forbidden", "不能修改自己或所有者的角色");
        }

        var previousRole = target.Role;
        if (previousRole == parsedRole.Value)
        {
            return Failure<bool>("validation_failed", "该成员已拥有所选角色");
        }

        target.Role = parsedRole.Value;
        target.UpdatedAtUtc = DateTime.UtcNow;
        var now = target.UpdatedAtUtc;
        var user = await db.UserAccounts.SingleAsync(x => x.Id == target.UserId, cancellationToken);
        db.Notifications.Add(new Notification
        {
            RecipientUserId = target.UserId,
            LedgerId = ledgerId,
            Type = NotificationType.LedgerMemberRoleChanged,
            Content = $"你在账本中的角色已从{RoleLabel(previousRole)}调整为{RoleLabel(target.Role)}。",
            CreatedAtUtc = now
        });
        AddAudit(ledgerId, actorUserId, LedgerActionType.ManageMembers, "LedgerMembership", target.Id,
            new { targetUserId = target.UserId, oldRole = previousRole.ToString(), newRole = target.Role.ToString() }, metadata, now);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return LedgerServiceResult<bool>.Success(true);
    }

    public async Task<LedgerServiceResult<bool>> RemoveAsync(
        Guid ledgerId,
        Guid membershipId,
        Guid actorUserId,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await LockActiveLedgerAsync(ledgerId, cancellationToken))
        {
            return Failure<bool>("ledger_not_found", "账本不存在或不可用");
        }

        var actor = await GetActiveMembershipAsync(ledgerId, actorUserId, cancellationToken);
        var target = await db.LedgerMemberships
            .SingleOrDefaultAsync(x => x.LedgerId == ledgerId
                && x.Id == membershipId
                && x.Status == MembershipStatus.Active,
                cancellationToken);
        if (actor is null || target is null)
        {
            return Failure<bool>(actor is null ? "forbidden" : "member_not_found",
                actor is null ? "无权管理该账本成员" : "成员不存在");
        }

        var isLeaving = target.UserId == actorUserId;
        if ((isLeaving && actor.Role == LedgerRole.Owner)
            || (!isLeaving && !CanManage(actor.Role, target.Role)))
        {
            return Failure<bool>("forbidden", isLeaving
                ? "所有者需先移交所有权才能退出账本"
                : "只能移除权限等级严格低于自己的成员");
        }

        var now = DateTime.UtcNow;
        target.Status = MembershipStatus.Inactive;
        target.LeftAtUtc = now;
        target.UpdatedAtUtc = now;
        if (!isLeaving)
        {
            db.Notifications.Add(new Notification
            {
                RecipientUserId = target.UserId,
                LedgerId = ledgerId,
                Type = NotificationType.LedgerMemberRemoved,
                Content = "你已被移出该账本；历史账目和未结算份额仍会保留。",
                CreatedAtUtc = now
            });
        }
        AddAudit(ledgerId, actorUserId, LedgerActionType.ManageMembers, "LedgerMembership", target.Id,
            new { targetUserId = target.UserId, role = target.Role.ToString(), action = isLeaving ? "Left" : "Removed" }, metadata, now);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return LedgerServiceResult<bool>.Success(true);
    }

    public async Task<LedgerServiceResult<bool>> TransferOwnershipAsync(
        Guid ledgerId,
        Guid membershipId,
        Guid actorUserId,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (!await LockActiveLedgerAsync(ledgerId, cancellationToken))
        {
            return Failure<bool>("ledger_not_found", "账本不存在或不可用");
        }

        var ledger = await db.Ledgers.SingleAsync(x => x.Id == ledgerId, cancellationToken);
        var actor = await GetActiveMembershipAsync(ledgerId, actorUserId, cancellationToken);
        var target = await db.LedgerMemberships
            .SingleOrDefaultAsync(x => x.LedgerId == ledgerId
                && x.Id == membershipId
                && x.Status == MembershipStatus.Active,
                cancellationToken);
        if (actor?.Role != LedgerRole.Owner || target is null)
        {
            return Failure<bool>(actor?.Role == LedgerRole.Owner ? "member_not_found" : "forbidden",
                actor?.Role == LedgerRole.Owner ? "成员不存在" : "只有所有者可以移交所有权");
        }

        if (target.UserId == actorUserId || target.Role == LedgerRole.Owner)
        {
            return Failure<bool>("validation_failed", "请选择另一位有效账本成员");
        }

        var now = DateTime.UtcNow;
        var previousOwnerId = actorUserId;
        actor.Role = LedgerRole.Admin;
        actor.UpdatedAtUtc = now;
        target.Role = LedgerRole.Owner;
        target.UpdatedAtUtc = now;
        ledger.OwnerUserId = target.UserId;
        ledger.UpdatedAtUtc = now;
        ledger.Version++;

        db.LedgerOwnershipTransfers.Add(new LedgerOwnershipTransfer
        {
            LedgerId = ledgerId,
            FromMembershipId = actor.Id,
            ToMembershipId = target.Id,
            Status = LedgerOwnershipTransferStatus.Completed,
            RequestedAtUtc = now,
            ExpiresAtUtc = now.AddDays(1),
            ResolvedAtUtc = now,
            Version = 1
        });
        db.Notifications.AddRange(
            new Notification
            {
                RecipientUserId = target.UserId,
                LedgerId = ledgerId,
                Type = NotificationType.LedgerOwnershipTransferred,
                Content = "你已成为该账本的新所有者。",
                CreatedAtUtc = now
            },
            new Notification
            {
                RecipientUserId = previousOwnerId,
                LedgerId = ledgerId,
                Type = NotificationType.LedgerOwnershipTransferred,
                Content = "账本所有权已移交给新所有者，你现在是管理员。",
                CreatedAtUtc = now
            });
        AddAudit(ledgerId, actorUserId, LedgerActionType.ManageMembers, "Ledger", ledgerId,
            new { previousOwnerUserId = previousOwnerId, newOwnerUserId = target.UserId, action = "OwnershipTransferred" }, metadata, now);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return LedgerServiceResult<bool>.Success(true);
    }

    private async Task<bool> LockActiveLedgerAsync(Guid ledgerId, CancellationToken cancellationToken)
    {
        var exists = await db.Ledgers.AnyAsync(x => x.Id == ledgerId
            && x.Status == LedgerStatus.Active, cancellationToken);
        if (!exists)
        {
            return false;
        }

        await ledgerWriteLock.AcquireAsync(ledgerId, cancellationToken);
        return await db.Ledgers.AnyAsync(x => x.Id == ledgerId
            && x.Status == LedgerStatus.Active, cancellationToken);
    }

    private Task<LedgerMembership?> GetActiveMembershipAsync(
        Guid ledgerId,
        Guid userId,
        CancellationToken cancellationToken) =>
        db.LedgerMemberships.SingleOrDefaultAsync(x => x.LedgerId == ledgerId
            && x.UserId == userId
            && x.Status == MembershipStatus.Active,
            cancellationToken);

    private async Task<LedgerServiceResult<bool>?> RequireOwnerAsync(
        Guid ledgerId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var membership = await GetActiveMembershipAsync(ledgerId, userId, cancellationToken);
        var ledgerExists = await db.Ledgers.AsNoTracking().AnyAsync(
            x => x.Id == ledgerId && x.Status == LedgerStatus.Active,
            cancellationToken);
        if (!ledgerExists)
        {
            return Failure<bool>("ledger_not_found", "账本不存在或不可用");
        }

        return membership?.Role == LedgerRole.Owner
            ? null
            : Failure<bool>("forbidden", "只有所有者可以邀请成员");
    }

    private static async IAsyncEnumerable<LedgerMemberCandidateResponse> EnumerateCandidatesAsync(
        IAsyncEnumerable<LedgerMemberCandidateResponse> source,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var candidate in source.WithCancellation(cancellationToken))
        {
            yield return candidate;
        }
    }

    private void AddAudit(
        Guid ledgerId,
        Guid actorUserId,
        LedgerActionType action,
        string targetType,
        Guid targetId,
        object details,
        AuthRequestMetadata metadata,
        DateTime createdAtUtc) =>
        db.AuditLogs.Add(new AuditLog
        {
            LedgerId = ledgerId,
            ActorUserId = actorUserId,
            Action = action,
            TargetType = targetType,
            TargetId = targetId,
            Result = OperationResult.Succeeded,
            RequestId = NormalizeRequestId(metadata.RequestId),
            Details = JsonSerializer.Serialize(details),
            CreatedAtUtc = createdAtUtc
        });

    private static LedgerMemberResponse ToResponse(LedgerMembership membership, UserAccount user) =>
        new(membership.Id, user.Id, user.Username, membership.Remark, membership.Role.ToString(),
            new DateTimeOffset(DateTime.SpecifyKind(membership.JoinedAtUtc, DateTimeKind.Utc)));

    private static LedgerRole? ParseAssignableRole(string? role) =>
        Enum.TryParse<LedgerRole>(role, ignoreCase: true, out var parsed)
            && Enum.IsDefined(parsed)
            && parsed != LedgerRole.Owner
                ? parsed
                : null;

    private static bool CanInvite(LedgerRole invitedRole) =>
        invitedRole is LedgerRole.Admin or LedgerRole.Member or LedgerRole.Viewer;

    private static bool CanManage(LedgerRole actorRole, LedgerRole targetRole) =>
        RoleRank(actorRole) < RoleRank(targetRole);

    private static int RoleRank(LedgerRole role) => role switch
    {
        LedgerRole.Owner => 0,
        LedgerRole.Admin => 1,
        LedgerRole.Member => 2,
        LedgerRole.Viewer => 3,
        _ => int.MaxValue
    };

    private static string RoleLabel(LedgerRole role) => role switch
    {
        LedgerRole.Owner => "所有者",
        LedgerRole.Admin => "管理员",
        LedgerRole.Member => "普通成员",
        LedgerRole.Viewer => "只读访客",
        _ => role.ToString()
    };

    private static string NormalizeUsername(string? username) =>
        (username ?? string.Empty).Trim().ToUpperInvariant();

    private static string NormalizeRequestId(string? requestId)
    {
        if (string.IsNullOrWhiteSpace(requestId))
        {
            return Guid.NewGuid().ToString("N");
        }

        var normalized = requestId.Trim();
        return normalized.Length <= 64 ? normalized : normalized[..64];
    }

    private static LedgerServiceResult<T> Failure<T>(string code, string message) =>
        LedgerServiceResult<T>.Failure(code, message);
}
