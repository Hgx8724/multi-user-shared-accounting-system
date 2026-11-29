using ExpenseSplit.Application.Authentication;
using ExpenseSplit.Application.Ledgers;
using ExpenseSplit.Contracts.Ledgers;
using ExpenseSplit.Domain.Common;
using ExpenseSplit.Domain.Expenses;
using ExpenseSplit.Domain.Identity;
using ExpenseSplit.Domain.Ledgers;
using ExpenseSplit.Infrastructure.Ledgers;
using ExpenseSplit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ExpenseSplit.Tests.Persistence;

[Collection(MySqlConstraintCollection.CollectionName)]
[Trait("Category", "Integration")]
public sealed class ExpenseEntryServiceTests(MySqlConstraintFixture fixture)
{
    [MySqlFact]
    public async Task MemberSubmission_ApprovalActivatesEntryAndPersistsBalancedShares()
    {
        var owner = CreateUser("entry_owner");
        var member = CreateUser("entry_member");
        var ledger = CreateLedger(owner.Id);
        var ownerMembership = CreateMembership(ledger.Id, owner.Id, LedgerRole.Owner);
        var memberMembership = CreateMembership(ledger.Id, member.Id, LedgerRole.Member);

        await using var context = fixture.CreateContext();
        context.AddRange(owner, member, ledger, ownerMembership, memberMembership);
        await context.SaveChangesAsync();
        var service = CreateService(context);
        var request = CreateRequest(10.01m, [ownerMembership.Id, memberMembership.Id]);

        var submitted = await service.SaveAsync(ledger.Id, null, member.Id, request, CreateMetadata());

        Assert.True(submitted.Succeeded);
        Assert.NotNull(submitted.Value);
        Assert.Equal("Pending", submitted.Value.Status);
        Assert.Empty(submitted.Value.Payments);
        Assert.Empty(submitted.Value.Shares);

        var approvals = await service.ListApprovalsAsync(ledger.Id, owner.Id);
        Assert.True(approvals.Succeeded);
        var approval = Assert.Single(approvals.Value!);
        Assert.Equal(memberMembership.Id, approval.ApplicantMembershipId);

        var review = await service.ReviewAsync(
            ledger.Id, approval.Id, owner.Id, true, null, CreateMetadata());

        Assert.True(review.Succeeded);
        var savedEntry = await context.ExpenseEntries.AsNoTracking().SingleAsync(x => x.Id == submitted.Value.Id);
        var shares = await context.SplitShares.AsNoTracking()
            .Where(x => x.LedgerId == ledger.Id)
            .OrderBy(x => x.MembershipId)
            .ToListAsync();
        var payment = await context.ExpensePayments.AsNoTracking().SingleAsync(x => x.EntryId == savedEntry.Id);
        var notification = await context.Notifications.AsNoTracking()
            .SingleAsync(x => x.RecipientUserId == member.Id && x.EntryId == savedEntry.Id);

        Assert.Equal(EntryStatus.Active, savedEntry.Status);
        Assert.Equal(2, shares.Count);
        Assert.Equal(1001, shares.Sum(x => x.AmountCents));
        Assert.Contains(shares, x => x.AmountCents == 501);
        Assert.Contains(shares, x => x.AmountCents == 500);
        Assert.Equal(memberMembership.Id, payment.PayerMembershipId);
        Assert.Equal(NotificationType.ApprovalApproved, notification.Type);
        Assert.Equal(0, await context.ChangeRecords.CountAsync(x => x.EntryId == savedEntry.Id));

        var modified = await service.SaveAsync(
            ledger.Id, savedEntry.Id, owner.Id, request with { Amount = 10.02m }, CreateMetadata());

        Assert.True(modified.Succeeded);
        Assert.Equal(10.02m, modified.Value!.Amount);
        Assert.Equal(1, await context.ChangeRecords.CountAsync(x => x.EntryId == savedEntry.Id));
        Assert.Contains(await context.Notifications.ToListAsync(), x =>
            x.RecipientUserId == member.Id
            && x.EntryId == savedEntry.Id
            && x.Type == NotificationType.EntryModified);
        Assert.Equal(memberMembership.Id,
            (await context.ExpensePayments.SingleAsync(x => x.EntryId == savedEntry.Id)).PayerMembershipId);
    }

    [MySqlFact]
    public async Task WithdrawUpdateRequest_DoesNotChangeTheExistingEntry()
    {
        var owner = CreateUser("withdraw_owner");
        var member = CreateUser("withdraw_member");
        var ledger = CreateLedger(owner.Id);
        var ownerMembership = CreateMembership(ledger.Id, owner.Id, LedgerRole.Owner);
        var memberMembership = CreateMembership(ledger.Id, member.Id, LedgerRole.Member);

        await using var context = fixture.CreateContext();
        context.AddRange(owner, member, ledger, ownerMembership, memberMembership);
        await context.SaveChangesAsync();
        var service = CreateService(context);
        var request = CreateRequest(10m, [ownerMembership.Id, memberMembership.Id]);
        request = request with
        {
            SplitMethod = "Manual",
            ManualShares =
            [
                new ManualSplitShareRequest(ownerMembership.Id, 4m),
                new ManualSplitShareRequest(memberMembership.Id, 6m)
            ]
        };

        var created = await service.SaveAsync(ledger.Id, null, owner.Id, request, CreateMetadata());
        Assert.True(created.Succeeded);
        var entry = await context.ExpenseEntries.SingleAsync(x => x.Id == created.Value!.Id);
        var originalVersion = entry.Version;
        var originalModifiedAt = entry.LastModifiedAtUtc;

        var updateRequest = request with { Amount = 12m, ManualShares =
        [
            new ManualSplitShareRequest(ownerMembership.Id, 5m),
            new ManualSplitShareRequest(memberMembership.Id, 7m)
        ] };
        var submitted = await service.SaveAsync(
            ledger.Id, entry.Id, member.Id, updateRequest, CreateMetadata());
        Assert.True(submitted.Succeeded);
        Assert.Equal("Active", submitted.Value!.Status);
        var duplicate = await service.SaveAsync(
            ledger.Id, entry.Id, member.Id, updateRequest, CreateMetadata());
        Assert.False(duplicate.Succeeded);
        Assert.Equal("approval_pending", duplicate.ErrorCode);

        var withdrawn = await service.WithdrawAsync(ledger.Id, entry.Id, member.Id, CreateMetadata());

        Assert.True(withdrawn.Succeeded);
        Assert.Equal(originalVersion, entry.Version);
        Assert.Equal(originalModifiedAt, entry.LastModifiedAtUtc);
        Assert.Equal(10m, entry.Amount);
        Assert.Equal(ApprovalStatus.Withdrawn,
            (await context.ApprovalRequests.SingleAsync(x => x.EntryId == entry.Id)).Status);
    }

    private static ExpenseEntryService CreateService(ExpenseSplitDbContext context) =>
        new(context, new TestLedgerWriteLock());

    private static UserAccount CreateUser(string prefix)
    {
        var username = $"{prefix}_{Guid.NewGuid():N}"[..20];
        return new UserAccount { Username = username, NormalizedUsername = username.ToUpperInvariant() };
    }

    private static Ledger CreateLedger(Guid ownerId) => new()
    {
        Name = "Expenses",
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

    private static SaveExpenseEntryRequest CreateRequest(decimal amount, IReadOnlyList<Guid> members) => new()
    {
        Purpose = "Shared expense",
        OccurredAtUtc = DateTimeOffset.UtcNow,
        Category = "Food",
        Amount = amount,
        SplitMethod = "Average",
        ParticipantMembershipIds = members
    };

    private static AuthRequestMetadata CreateMetadata() =>
        new("127.0.0.1", "ExpenseSplit.Tests", Guid.NewGuid().ToString("N"));

    private sealed class TestLedgerWriteLock : ILedgerWriteLock
    {
        public Task AcquireAsync(Guid ledgerId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
