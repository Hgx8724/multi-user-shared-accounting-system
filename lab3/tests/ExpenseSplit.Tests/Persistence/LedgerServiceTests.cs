using ExpenseSplit.Application.Authentication;
using ExpenseSplit.Domain.Auditing;
using ExpenseSplit.Domain.Common;
using ExpenseSplit.Domain.Expenses;
using ExpenseSplit.Domain.Identity;
using ExpenseSplit.Domain.Ledgers;
using ExpenseSplit.Infrastructure.Ledgers;
using Microsoft.EntityFrameworkCore;

namespace ExpenseSplit.Tests.Persistence;

[Collection(MySqlConstraintCollection.CollectionName)]
[Trait("Category", "Integration")]
public sealed class LedgerServiceTests(MySqlConstraintFixture fixture)
{
    [MySqlFact]
    public async Task CreateAsync_CreatesLedgerOwnerMembershipAndAuditTogether()
    {
        var username = $"ledger_owner_{Guid.NewGuid():N}"[..20];
        var user = new UserAccount
        {
            Username = username,
            NormalizedUsername = username.ToUpperInvariant()
        };
        await using var context = fixture.CreateContext();
        context.UserAccounts.Add(user);
        await context.SaveChangesAsync();
        var service = CreateService(context);

        var result = await service.CreateAsync(
            user.Id,
            "  Weekend trip  ",
            CreateMetadata());

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Value);
        Assert.Equal("Weekend trip", result.Value.Name);
        Assert.Equal("Owner", result.Value.Role);
        Assert.Equal(1, result.Value.MemberCount);

        var ledger = await context.Ledgers.SingleAsync(x => x.Id == result.Value.Id);
        var membership = await context.LedgerMemberships.SingleAsync(
            x => x.LedgerId == ledger.Id && x.UserId == user.Id);
        var audit = await context.AuditLogs.SingleAsync(x => x.LedgerId == ledger.Id);

        Assert.Equal(user.Id, ledger.OwnerUserId);
        Assert.Equal(LedgerStatus.Active, ledger.Status);
        Assert.Equal(MembershipStatus.Active, membership.Status);
        Assert.Equal(LedgerRole.Owner, membership.Role);
        Assert.Equal(LedgerActionType.Create, audit.Action);
        Assert.Equal(user.Id, audit.ActorUserId);
        Assert.Equal(ledger.Id, audit.TargetId);
        Assert.Equal(OperationResult.Succeeded, audit.Result);
    }

    [MySqlFact]
    public async Task CreateAsync_RejectsBlankNamesWithoutPersisting()
    {
        await using var context = fixture.CreateContext();
        var service = CreateService(context);
        var ledgerCountBefore = await context.Ledgers.CountAsync();

        foreach (var name in new[] { string.Empty, "   " })
        {
            var result = await service.CreateAsync(Guid.NewGuid(), name, CreateMetadata());

            Assert.False(result.Succeeded);
            Assert.Equal("validation_failed", result.ErrorCode);
            Assert.Contains("name", result.FieldErrors!.Keys);
        }

        Assert.Equal(ledgerCountBefore, await context.Ledgers.CountAsync());
    }

    [MySqlFact]
    public async Task ListAsync_ReturnsOnlyCurrentMembershipsAndVisibleLedgerStatuses()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var username = $"ledger_member_{suffix}";
        var otherUsername = $"ledger_other_{suffix}";
        var user = new UserAccount
        {
            Username = username,
            NormalizedUsername = username.ToUpperInvariant()
        };
        var otherUser = new UserAccount
        {
            Username = otherUsername,
            NormalizedUsername = otherUsername.ToUpperInvariant()
        };
        var active = CreateLedger(user.Id, "Active ledger", LedgerStatus.Active);
        var archived = CreateLedger(user.Id, "Archived ledger", LedgerStatus.Archived);
        var pendingDeletion = CreateLedger(user.Id, "Pending ledger", LedgerStatus.PendingDeletion);
        pendingDeletion.DeletionRequestedAtUtc = DateTime.UtcNow;
        pendingDeletion.DeletionRequestedByUserId = user.Id;
        pendingDeletion.DeletionScheduledAtUtc = DateTime.UtcNow.AddDays(1);
        var deleted = CreateLedger(user.Id, "Deleted ledger", LedgerStatus.Deleted);
        deleted.DeletedAtUtc = DateTime.UtcNow;
        deleted.DeletedByUserId = user.Id;
        deleted.RetentionUntilUtc = DateTime.UtcNow.AddYears(1);
        var otherLedger = CreateLedger(otherUser.Id, "Other user's ledger", LedgerStatus.Active);

        await using var context = fixture.CreateContext();
        context.AddRange(user, otherUser, active, archived, pendingDeletion, deleted, otherLedger);
        context.LedgerMemberships.AddRange(
            CreateMembership(active.Id, user.Id, LedgerRole.Owner),
            CreateMembership(active.Id, otherUser.Id, LedgerRole.Member),
            CreateMembership(archived.Id, user.Id, LedgerRole.Admin),
            CreateMembership(pendingDeletion.Id, user.Id, LedgerRole.Owner),
            CreateMembership(pendingDeletion.Id, otherUser.Id, LedgerRole.Member),
            CreateMembership(deleted.Id, user.Id, LedgerRole.Owner),
            CreateMembership(otherLedger.Id, otherUser.Id, LedgerRole.Owner));
        await context.SaveChangesAsync();

        var service = CreateService(context);
        var result = await service.ListAsync(user.Id);

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Value);
        Assert.Equal(3, result.Value.Count);
        Assert.Contains(result.Value, x => x.Id == active.Id && x.MemberCount == 2 && x.Role == "Owner");
        Assert.Contains(result.Value, x => x.Id == archived.Id && x.Role == "Admin");
        var pendingSummary = Assert.Single(result.Value, x => x.Id == pendingDeletion.Id);
        Assert.Equal("PendingDeletion", pendingSummary.Status);
        Assert.NotNull(pendingSummary.DeletionScheduledAtUtc);
        Assert.True(Math.Abs((pendingSummary.DeletionScheduledAtUtc.Value.UtcDateTime
            - pendingDeletion.DeletionScheduledAtUtc!.Value).TotalSeconds) < 1);
        Assert.DoesNotContain(result.Value, x => x.Id == deleted.Id);
        Assert.DoesNotContain(result.Value, x => x.Id == otherLedger.Id);

        var memberLedgers = await service.ListAsync(otherUser.Id);
        Assert.DoesNotContain(memberLedgers.Value!, x => x.Id == pendingDeletion.Id);
    }

    [MySqlFact]
    public async Task RequestDeletion_EnforcesOwnerVersionAndGracePeriodCancellationIdempotently()
    {
        var owner = CreateUser("delete_owner");
        var member = CreateUser("delete_member");
        var ledger = CreateLedger(owner.Id, "Deletion test", LedgerStatus.Active);
        ledger.Version = 7;
        var ownerMembership = CreateMembership(ledger.Id, owner.Id, LedgerRole.Owner);
        var memberMembership = CreateMembership(ledger.Id, member.Id, LedgerRole.Member);
        var invitation = new LedgerInvitation
        {
            LedgerId = ledger.Id,
            InvitedByMembershipId = ownerMembership.Id,
            InviteCodeHash = Guid.NewGuid().ToString("N"),
            ExpiresAtUtc = DateTime.UtcNow.AddDays(1)
        };

        await using var context = fixture.CreateContext();
        context.AddRange(owner, member, ledger, ownerMembership, memberMembership, invitation);
        await context.SaveChangesAsync();
        var service = CreateService(context);

        var nonOwner = await service.RequestDeletionAsync(
            ledger.Id, member.Id, ledger.Version, "non-owner-key", null, CreateMetadata());
        var staleVersion = await service.RequestDeletionAsync(
            ledger.Id, owner.Id, ledger.Version - 1, "stale-version-key", null, CreateMetadata());

        Assert.False(nonOwner.Succeeded);
        Assert.Equal("forbidden", nonOwner.ErrorCode);
        Assert.False(staleVersion.Succeeded);
        Assert.Equal("ledger_version_conflict", staleVersion.ErrorCode);
        Assert.Equal(LedgerStatus.Active, ledger.Status);

        var requested = await service.RequestDeletionAsync(
            ledger.Id, owner.Id, ledger.Version, "request-key", "Closing this ledger", CreateMetadata());
        var repeatedRequest = await service.RequestDeletionAsync(
            ledger.Id, owner.Id, ledger.Version, "request-key", "Closing this ledger", CreateMetadata());

        Assert.True(requested.Succeeded);
        Assert.NotNull(requested.Value);
        Assert.Equal("PendingDeletion", requested.Value.Status);
        Assert.Equal(ledger.Version, requested.Value.Version);
        Assert.InRange(requested.Value.DeletionScheduledAtUtc!.Value.UtcDateTime, DateTime.UtcNow.AddDays(6), DateTime.UtcNow.AddDays(8));
        Assert.True(repeatedRequest.Succeeded);
        Assert.Equal(requested.Value, repeatedRequest.Value);
        var deletionRequest = await context.LedgerDeletionRequests.SingleAsync(x => x.LedgerId == ledger.Id);
        Assert.Equal(LedgerDeletionRequestStatus.Pending, deletionRequest.Status);
        Assert.Equal("request-key", deletionRequest.IdempotencyKey);
        Assert.Equal("Closing this ledger", deletionRequest.Reason);
        Assert.NotNull(invitation.RevokedAtUtc);
        Assert.Equal(2, await context.Notifications.CountAsync(x =>
            x.LedgerId == ledger.Id && x.Type == NotificationType.LedgerDeletionRequested));

        var cancelled = await service.CancelDeletionAsync(ledger.Id, owner.Id, "cancel-key", CreateMetadata());
        var repeatedCancellation = await service.CancelDeletionAsync(ledger.Id, owner.Id, "cancel-key", CreateMetadata());

        Assert.True(cancelled.Succeeded);
        Assert.Equal("Active", cancelled.Value!.Status);
        Assert.True(repeatedCancellation.Succeeded);
        Assert.Equal(cancelled.Value, repeatedCancellation.Value);
        Assert.Equal(LedgerStatus.Active, ledger.Status);
        Assert.Equal(LedgerDeletionRequestStatus.Cancelled, deletionRequest.Status);
        Assert.Equal("cancel-key", deletionRequest.CancellationIdempotencyKey);
        Assert.NotNull(deletionRequest.CancelledAtUtc);
        Assert.Equal(2, await context.Notifications.CountAsync(x =>
            x.LedgerId == ledger.Id && x.Type == NotificationType.LedgerDeletionCancelled));
        Assert.Equal(2, await context.AuditLogs.CountAsync(x => x.LedgerId == ledger.Id));
        Assert.Equal(MembershipStatus.Active, memberMembership.Status);
    }

    [MySqlFact]
    public async Task ProcessDueDeletionRequests_DeletesLogicallyAndRetainsHistory()
    {
        var owner = CreateUser("delete_due_owner");
        var member = CreateUser("delete_due_member");
        var ledger = CreateLedger(owner.Id, "Due deletion", LedgerStatus.Active);
        var ownerMembership = CreateMembership(ledger.Id, owner.Id, LedgerRole.Owner);
        var memberMembership = CreateMembership(ledger.Id, member.Id, LedgerRole.Member);

        await using var context = fixture.CreateContext();
        context.AddRange(owner, member, ledger, ownerMembership, memberMembership);
        await context.SaveChangesAsync();
        var service = CreateService(context);
        var requested = await service.RequestDeletionAsync(
            ledger.Id, owner.Id, ledger.Version, "due-request-key", null, CreateMetadata());
        Assert.True(requested.Succeeded);

        var deletionRequest = await context.LedgerDeletionRequests.SingleAsync(x => x.LedgerId == ledger.Id);
        deletionRequest.ExecuteAfterUtc = DateTime.UtcNow.AddMinutes(-1);
        await context.SaveChangesAsync();

        var processed = await service.ProcessDueDeletionRequestsAsync();
        var repeatedProcessing = await service.ProcessDueDeletionRequestsAsync();

        Assert.Equal(1, processed);
        Assert.Equal(0, repeatedProcessing);
        Assert.Equal(LedgerStatus.Deleted, ledger.Status);
        Assert.Equal(owner.Id, ledger.DeletedByUserId);
        Assert.NotNull(ledger.DeletedAtUtc);
        Assert.True(ledger.RetentionUntilUtc > ledger.DeletedAtUtc);
        Assert.Equal(LedgerDeletionRequestStatus.Executed, deletionRequest.Status);
        Assert.NotNull(deletionRequest.ExecutedAtUtc);
        Assert.Equal(MembershipStatus.Inactive, ownerMembership.Status);
        Assert.Equal(MembershipStatus.Inactive, memberMembership.Status);
        Assert.NotNull(memberMembership.LeftAtUtc);
        Assert.Equal(2, await context.Notifications.CountAsync(x =>
            x.LedgerId == ledger.Id && x.Type == NotificationType.LedgerDeleted));
        Assert.Equal(2, await context.AuditLogs.CountAsync(x => x.LedgerId == ledger.Id));
        Assert.True(await context.Ledgers.AnyAsync(x => x.Id == ledger.Id));
        Assert.Empty((await service.ListAsync(owner.Id)).Value!);
    }

    [MySqlFact]
    public async Task RequestDeletion_RejectsPendingApprovalsAndListsTheBlocker()
    {
        var owner = CreateUser("delete_blocked");
        var ledger = CreateLedger(owner.Id, "Blocked deletion", LedgerStatus.Active);
        var membership = CreateMembership(ledger.Id, owner.Id, LedgerRole.Owner);
        var approval = new ApprovalRequest
        {
            LedgerId = ledger.Id,
            ApplicantMembershipId = membership.Id,
            TargetMembershipId = membership.Id,
            RequestType = ApprovalRequestType.ChangeMemberRemark,
            PayloadSnapshot = "{}",
            Status = ApprovalStatus.Pending
        };

        await using var context = fixture.CreateContext();
        context.AddRange(owner, ledger, membership, approval);
        await context.SaveChangesAsync();
        var service = CreateService(context);

        var result = await service.RequestDeletionAsync(
            ledger.Id, owner.Id, ledger.Version, "blocked-key", null, CreateMetadata());

        Assert.False(result.Succeeded);
        Assert.Equal("ledger_deletion_blocked", result.ErrorCode);
        Assert.Contains("待审核申请", result.ErrorMessage);
        Assert.Equal(LedgerStatus.Active, ledger.Status);
        Assert.Empty(await context.LedgerDeletionRequests.Where(x => x.LedgerId == ledger.Id).ToListAsync());
    }

    private static UserAccount CreateUser(string prefix)
    {
        var username = $"{prefix}_{Guid.NewGuid():N}"[..20];
        return new UserAccount { Username = username, NormalizedUsername = username.ToUpperInvariant() };
    }

    private static Ledger CreateLedger(Guid ownerUserId, string name, LedgerStatus status) => new()
    {
        OwnerUserId = ownerUserId,
        Name = name,
        Status = status
    };

    private static LedgerMembership CreateMembership(Guid ledgerId, Guid userId, LedgerRole role) => new()
    {
        LedgerId = ledgerId,
        UserId = userId,
        Role = role,
        Status = MembershipStatus.Active
    };

    private static LedgerService CreateService(ExpenseSplit.Infrastructure.Persistence.ExpenseSplitDbContext context) =>
        new(context, new TestLedgerWriteLock());

    private static AuthRequestMetadata CreateMetadata() =>
        new("127.0.0.1", "ExpenseSplit.Tests", Guid.NewGuid().ToString("N"));

    private sealed class TestLedgerWriteLock : ExpenseSplit.Application.Ledgers.ILedgerWriteLock
    {
        public Task AcquireAsync(Guid ledgerId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
