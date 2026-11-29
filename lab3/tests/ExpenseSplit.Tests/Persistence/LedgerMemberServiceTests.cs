using ExpenseSplit.Application.Authentication;
using ExpenseSplit.Application.Ledgers;
using ExpenseSplit.Contracts.Ledgers;
using ExpenseSplit.Domain.Auditing;
using ExpenseSplit.Domain.Common;
using ExpenseSplit.Domain.Identity;
using ExpenseSplit.Domain.Ledgers;
using ExpenseSplit.Infrastructure.Ledgers;
using Microsoft.EntityFrameworkCore;

namespace ExpenseSplit.Tests.Persistence;

[Collection(MySqlConstraintCollection.CollectionName)]
[Trait("Category", "Integration")]
public sealed class LedgerMemberServiceTests(MySqlConstraintFixture fixture)
{
    [MySqlFact]
    public async Task SearchAndInvite_StreamsMatchingActiveUsersAndCreatesMembershipAndNotice()
    {
        var owner = CreateUser("member_owner");
        var invitee = CreateUser($"wanted_{Guid.NewGuid():N}"[..20]);
        var inactive = CreateUser($"inactive_{Guid.NewGuid():N}"[..20]);
        inactive.Status = AccountStatus.Disabled;
        var ledger = CreateLedger(owner.Id);
        var ownerMembership = CreateMembership(ledger.Id, owner.Id, LedgerRole.Owner);

        await using var context = fixture.CreateContext();
        context.AddRange(owner, invitee, inactive, ledger, ownerMembership);
        await context.SaveChangesAsync();
        var service = CreateService(context);

        var search = await service.SearchCandidatesAsync(ledger.Id, owner.Id, "ANTED");
        Assert.True(search.Succeeded);
        Assert.NotNull(search.Value);
        var candidates = new List<LedgerMemberCandidateResponse>();
        await foreach (var candidate in search.Value)
        {
            candidates.Add(candidate);
        }

        Assert.Single(candidates);
        Assert.Equal(invitee.Id, candidates[0].UserId);

        var invitation = await service.InviteAsync(
            ledger.Id, owner.Id, invitee.Username, "Admin", CreateMetadata());

        Assert.True(invitation.Succeeded);
        Assert.Equal("Admin", invitation.Value!.Role);
        var savedMembership = await context.LedgerMemberships.SingleAsync(
            x => x.LedgerId == ledger.Id && x.UserId == invitee.Id && x.Status == MembershipStatus.Active);
        var notice = await context.Notifications.SingleAsync(
            x => x.LedgerId == ledger.Id && x.RecipientUserId == invitee.Id);
        var audit = await context.AuditLogs.SingleAsync(x => x.LedgerId == ledger.Id);
        Assert.Equal(LedgerRole.Admin, savedMembership.Role);
        Assert.Equal(NotificationType.LedgerMemberInvited, notice.Type);
        Assert.Equal(LedgerActionType.ManageMembers, audit.Action);
    }

    [MySqlFact]
    public async Task OnlyOwnerCanInviteAndAdminCanRemoveOnlyLowerRoleMembers()
    {
        var owner = CreateUser($"owner_{Guid.NewGuid():N}"[..20]);
        var admin = CreateUser($"admin_{Guid.NewGuid():N}"[..20]);
        var member = CreateUser($"member_{Guid.NewGuid():N}"[..20]);
        var peerAdmin = CreateUser($"peer_{Guid.NewGuid():N}"[..20]);
        var invitee = CreateUser($"invite_{Guid.NewGuid():N}"[..20]);
        var ledger = CreateLedger(owner.Id);
        var adminMembership = CreateMembership(ledger.Id, admin.Id, LedgerRole.Admin);
        var peerMembership = CreateMembership(ledger.Id, peerAdmin.Id, LedgerRole.Admin);
        var memberMembership = CreateMembership(ledger.Id, member.Id, LedgerRole.Member);

        await using var context = fixture.CreateContext();
        context.AddRange(owner, admin, member, peerAdmin, invitee, ledger,
            CreateMembership(ledger.Id, owner.Id, LedgerRole.Owner), adminMembership, peerMembership, memberMembership);
        await context.SaveChangesAsync();
        var service = CreateService(context);

        var invitePeer = await service.InviteAsync(ledger.Id, admin.Id, peerAdmin.Username, "Admin", CreateMetadata());
        var inviteMember = await service.InviteAsync(ledger.Id, admin.Id, invitee.Username, "Member", CreateMetadata());
        var removePeer = await service.RemoveAsync(ledger.Id, peerMembership.Id, admin.Id, CreateMetadata());
        var removeMember = await service.RemoveAsync(ledger.Id, memberMembership.Id, admin.Id, CreateMetadata());

        Assert.False(invitePeer.Succeeded);
        Assert.Equal("forbidden", invitePeer.ErrorCode);
        Assert.False(inviteMember.Succeeded);
        Assert.Equal("forbidden", inviteMember.ErrorCode);
        Assert.False(removePeer.Succeeded);
        Assert.Equal("forbidden", removePeer.ErrorCode);
        Assert.True(removeMember.Succeeded);
        Assert.Equal(MembershipStatus.Inactive, memberMembership.Status);
        Assert.NotNull(memberMembership.LeftAtUtc);
        Assert.Contains(await context.Notifications.ToListAsync(), x =>
            x.RecipientUserId == member.Id && x.Type == NotificationType.LedgerMemberRemoved);
    }

    [MySqlFact]
    public async Task NonOwnerCanLeaveButOwnerMustTransferOwnershipFirst()
    {
        var owner = CreateUser($"owner_{Guid.NewGuid():N}"[..20]);
        var member = CreateUser($"member_{Guid.NewGuid():N}"[..20]);
        var ledger = CreateLedger(owner.Id);
        var ownerMembership = CreateMembership(ledger.Id, owner.Id, LedgerRole.Owner);
        var memberMembership = CreateMembership(ledger.Id, member.Id, LedgerRole.Member);

        await using var context = fixture.CreateContext();
        context.AddRange(owner, member, ledger, ownerMembership, memberMembership);
        await context.SaveChangesAsync();
        var service = CreateService(context);

        var ownerLeave = await service.RemoveAsync(ledger.Id, ownerMembership.Id, owner.Id, CreateMetadata());
        var memberLeave = await service.RemoveAsync(ledger.Id, memberMembership.Id, member.Id, CreateMetadata());

        Assert.False(ownerLeave.Succeeded);
        Assert.Equal("forbidden", ownerLeave.ErrorCode);
        Assert.Equal(MembershipStatus.Active, ownerMembership.Status);
        Assert.True(memberLeave.Succeeded);
        Assert.Equal(MembershipStatus.Inactive, memberMembership.Status);
        Assert.NotNull(memberMembership.LeftAtUtc);
        Assert.Empty(await context.Notifications.Where(x => x.LedgerId == ledger.Id).ToListAsync());
        Assert.Contains(await context.AuditLogs.ToListAsync(), x => x.TargetId == memberMembership.Id);
    }

    [MySqlFact]
    public async Task ChangeRole_IsOwnerOnlyAndNotifiesTarget()
    {
        var owner = CreateUser($"owner_{Guid.NewGuid():N}"[..20]);
        var admin = CreateUser($"admin_{Guid.NewGuid():N}"[..20]);
        var member = CreateUser($"member_{Guid.NewGuid():N}"[..20]);
        var ledger = CreateLedger(owner.Id);
        var ownerMembership = CreateMembership(ledger.Id, owner.Id, LedgerRole.Owner);
        var adminMembership = CreateMembership(ledger.Id, admin.Id, LedgerRole.Admin);
        var memberMembership = CreateMembership(ledger.Id, member.Id, LedgerRole.Member);

        await using var context = fixture.CreateContext();
        context.AddRange(owner, admin, member, ledger, ownerMembership, adminMembership, memberMembership);
        await context.SaveChangesAsync();
        var service = CreateService(context);

        var denied = await service.ChangeRoleAsync(
            ledger.Id, memberMembership.Id, admin.Id, "Viewer", CreateMetadata());
        var changed = await service.ChangeRoleAsync(
            ledger.Id, memberMembership.Id, owner.Id, "Viewer", CreateMetadata());

        Assert.False(denied.Succeeded);
        Assert.Equal("forbidden", denied.ErrorCode);
        Assert.True(changed.Succeeded);
        Assert.Equal(LedgerRole.Viewer, memberMembership.Role);
        Assert.Contains(await context.Notifications.ToListAsync(), x =>
            x.RecipientUserId == member.Id && x.Type == NotificationType.LedgerMemberRoleChanged);
    }

    [MySqlFact]
    public async Task TransferOwnership_UpdatesBothRolesAndWritesTransferAndNotifications()
    {
        var owner = CreateUser($"owner_{Guid.NewGuid():N}"[..20]);
        var nextOwner = CreateUser($"next_{Guid.NewGuid():N}"[..20]);
        var ledger = CreateLedger(owner.Id);
        var ownerMembership = CreateMembership(ledger.Id, owner.Id, LedgerRole.Owner);
        var targetMembership = CreateMembership(ledger.Id, nextOwner.Id, LedgerRole.Member);

        await using var context = fixture.CreateContext();
        context.AddRange(owner, nextOwner, ledger, ownerMembership, targetMembership);
        await context.SaveChangesAsync();
        var service = CreateService(context);

        var transfer = await service.TransferOwnershipAsync(
            ledger.Id, targetMembership.Id, owner.Id, CreateMetadata());

        Assert.True(transfer.Succeeded);
        Assert.Equal(nextOwner.Id, ledger.OwnerUserId);
        Assert.Equal(LedgerRole.Admin, ownerMembership.Role);
        Assert.Equal(LedgerRole.Owner, targetMembership.Role);
        Assert.Equal(LedgerOwnershipTransferStatus.Completed,
            (await context.LedgerOwnershipTransfers.SingleAsync(x => x.LedgerId == ledger.Id)).Status);
        Assert.Equal(2, await context.Notifications.CountAsync(x =>
            x.LedgerId == ledger.Id && x.Type == NotificationType.LedgerOwnershipTransferred));
    }

    private static LedgerMemberService CreateService(ExpenseSplit.Infrastructure.Persistence.ExpenseSplitDbContext context) =>
        new(context, new TestLedgerWriteLock());

    private static UserAccount CreateUser(string prefix)
    {
        var username = prefix.Length <= 32 ? prefix : prefix[..32];
        return new UserAccount
        {
            Username = username,
            NormalizedUsername = username.ToUpperInvariant()
        };
    }

    private static Ledger CreateLedger(Guid ownerId) => new()
    {
        Name = "Members",
        OwnerUserId = ownerId,
        Status = LedgerStatus.Active
    };

    private static LedgerMembership CreateMembership(Guid ledgerId, Guid userId, LedgerRole role) => new()
    {
        LedgerId = ledgerId,
        UserId = userId,
        Role = role,
        Status = MembershipStatus.Active
    };

    private static AuthRequestMetadata CreateMetadata() =>
        new("127.0.0.1", "ExpenseSplit.Tests", Guid.NewGuid().ToString("N"));

    private sealed class TestLedgerWriteLock : ILedgerWriteLock
    {
        public Task AcquireAsync(Guid ledgerId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
