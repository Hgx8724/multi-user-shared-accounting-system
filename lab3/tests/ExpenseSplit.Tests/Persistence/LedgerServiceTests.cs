using ExpenseSplit.Application.Authentication;
using ExpenseSplit.Domain.Auditing;
using ExpenseSplit.Domain.Common;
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
        var service = new LedgerService(context);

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
        var service = new LedgerService(context);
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
            CreateMembership(deleted.Id, user.Id, LedgerRole.Owner),
            CreateMembership(otherLedger.Id, otherUser.Id, LedgerRole.Owner));
        await context.SaveChangesAsync();

        var service = new LedgerService(context);
        var result = await service.ListAsync(user.Id);

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Value);
        Assert.Equal(2, result.Value.Count);
        Assert.Contains(result.Value, x => x.Id == active.Id && x.MemberCount == 2 && x.Role == "Owner");
        Assert.Contains(result.Value, x => x.Id == archived.Id && x.Role == "Admin");
        Assert.DoesNotContain(result.Value, x => x.Id == pendingDeletion.Id);
        Assert.DoesNotContain(result.Value, x => x.Id == deleted.Id);
        Assert.DoesNotContain(result.Value, x => x.Id == otherLedger.Id);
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

    private static AuthRequestMetadata CreateMetadata() =>
        new("127.0.0.1", "ExpenseSplit.Tests", Guid.NewGuid().ToString("N"));
}
