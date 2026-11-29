using ExpenseSplit.Application.Authentication;
using ExpenseSplit.Application.Ledgers;
using ExpenseSplit.Application.Settlements;
using ExpenseSplit.Domain.Auditing;
using ExpenseSplit.Domain.Common;
using ExpenseSplit.Domain.Expenses;
using ExpenseSplit.Domain.Identity;
using ExpenseSplit.Domain.Ledgers;
using ExpenseSplit.Domain.Settlements;
using ExpenseSplit.Infrastructure.Persistence;
using ExpenseSplit.Infrastructure.Settlements;
using Microsoft.EntityFrameworkCore;

namespace ExpenseSplit.Tests.Persistence;

[Collection(MySqlConstraintCollection.CollectionName)]
[Trait("Category", "Integration")]
public sealed class SettlementServiceTests(MySqlConstraintFixture fixture)
{
    [MySqlFact]
    public async Task CreateAsync_SettlesEntriesOnceAndReturnsIdempotentReport()
    {
        var owner = CreateUser("settle_owner");
        var formerMember = CreateUser("settle_former");
        var ledger = CreateLedger(owner.Id);
        var ownerMembership = CreateMembership(ledger.Id, owner.Id, LedgerRole.Owner);
        var formerMembership = CreateMembership(ledger.Id, formerMember.Id, LedgerRole.Member);
        formerMembership.Status = MembershipStatus.Inactive;
        formerMembership.LeftAtUtc = DateTime.UtcNow;
        var entry = new ExpenseEntry
        {
            LedgerId = ledger.Id,
            CreatorMembershipId = ownerMembership.Id,
            Purpose = "Shared meal",
            OccurredAtUtc = DateTime.UtcNow.AddDays(-1),
            Category = PresetCategory.Food,
            Amount = 20m,
            Status = EntryStatus.Active,
            Version = 1
        };
        var plan = new ExpenseSplitPlan
        {
            LedgerId = ledger.Id,
            EntryId = entry.Id,
            StrategyType = SplitMethod.Manual,
            ParticipantCount = 2,
            TotalCents = 2000
        };

        await using var context = fixture.CreateContext();
        context.AddRange(owner, formerMember, ledger, ownerMembership, formerMembership, entry, plan);
        context.ExpensePayments.Add(new ExpensePayment
        {
            LedgerId = ledger.Id,
            EntryId = entry.Id,
            PayerMembershipId = ownerMembership.Id,
            Amount = 20m
        });
        context.SplitShares.AddRange(
            new SplitShare
            {
                LedgerId = ledger.Id,
                SplitPlanId = plan.Id,
                MembershipId = ownerMembership.Id,
                AmountCents = 667
            },
            new SplitShare
            {
                LedgerId = ledger.Id,
                SplitPlanId = plan.Id,
                MembershipId = formerMembership.Id,
                AmountCents = 1333
            });
        await context.SaveChangesAsync();
        var service = CreateService(context);

        var preview = await service.GetPreviewAsync(ledger.Id, owner.Id);

        Assert.True(preview.Succeeded);
        Assert.NotNull(preview.Value);
        Assert.Equal(1, preview.Value.EntryCount);
        Assert.Equal(20m, preview.Value.TotalAmount);
        Assert.Equal(2, preview.Value.Lines.Count);
        Assert.Contains(preview.Value.Lines, x => x.MembershipId == ownerMembership.Id && x.NetAmount == 13.33m);
        Assert.Contains(preview.Value.Lines, x => x.MembershipId == formerMembership.Id && x.NetAmount == -13.33m);
        var suggestedTransfer = Assert.Single(preview.Value.Transfers);
        Assert.Equal(formerMembership.Id, suggestedTransfer.DebtorMembershipId);
        Assert.Equal(ownerMembership.Id, suggestedTransfer.CreditorMembershipId);
        Assert.Equal(13.33m, suggestedTransfer.Amount);
        Assert.StartsWith("settle_former_", suggestedTransfer.DebtorName);

        var created = await service.CreateAsync(
            ledger.Id, owner.Id, "settlement-key-1", CreateMetadata());

        Assert.True(created.Succeeded);
        Assert.NotNull(created.Value);
        Assert.False(created.Value.AlreadyExisted);
        Assert.Equal(entry.Id, Assert.Single(created.Value.Report.Entries).EntryId);
        Assert.Equal(EntryStatus.Settled, entry.Status);
        Assert.Equal(2, await context.SettlementLines.CountAsync(x => x.ReportId == created.Value.Report.Id));
        Assert.Equal(1, await context.SettlementTransfers.CountAsync(x => x.ReportId == created.Value.Report.Id));
        Assert.Equal(1, await context.AuditLogs.CountAsync(x => x.TargetId == created.Value.Report.Id));
        Assert.Equal(1, await context.Notifications.CountAsync(x =>
            x.LedgerId == ledger.Id && x.Type == NotificationType.SettlementGenerated));

        var repeated = await service.CreateAsync(
            ledger.Id, owner.Id, "settlement-key-1", CreateMetadata());

        Assert.True(repeated.Succeeded);
        Assert.True(repeated.Value!.AlreadyExisted);
        Assert.Equal(created.Value.Report.Id, repeated.Value.Report.Id);
        Assert.Equal(1, await context.SettlementReports.CountAsync(x => x.LedgerId == ledger.Id));
        Assert.Equal(1, await context.SettlementTransfers.CountAsync(x => x.LedgerId == ledger.Id));

        var reports = await service.ListReportsAsync(ledger.Id, owner.Id);

        Assert.True(reports.Succeeded);
        var summary = Assert.Single(reports.Value!);
        Assert.Equal(created.Value.Report.Id, summary.Id);
        Assert.Equal(ledger.Name, summary.LedgerName);
        Assert.StartsWith("settle_owner_", summary.GeneratedByName);
        Assert.Equal(1, summary.EntryCount);
        Assert.Equal(20m, summary.TotalAmount);
    }

    [MySqlFact]
    public async Task CreateAsync_RejectsMembersAndEmptyLedgersWithoutCreatingReports()
    {
        var owner = CreateUser("settle_owner");
        var member = CreateUser("settle_member");
        var ledger = CreateLedger(owner.Id);
        var ownerMembership = CreateMembership(ledger.Id, owner.Id, LedgerRole.Owner);
        var memberMembership = CreateMembership(ledger.Id, member.Id, LedgerRole.Member);

        await using var context = fixture.CreateContext();
        context.AddRange(owner, member, ledger, ownerMembership, memberMembership);
        await context.SaveChangesAsync();
        var service = CreateService(context);

        var denied = await service.CreateAsync(
            ledger.Id, member.Id, "member-key", CreateMetadata());
        var empty = await service.CreateAsync(
            ledger.Id, owner.Id, "empty-key", CreateMetadata());

        Assert.False(denied.Succeeded);
        Assert.Equal("forbidden", denied.ErrorCode);
        Assert.False(empty.Succeeded);
        Assert.Equal("no_unsettled_entries", empty.ErrorCode);
        Assert.Equal(0, await context.SettlementReports.CountAsync(x => x.LedgerId == ledger.Id));
    }

    private static SettlementService CreateService(ExpenseSplitDbContext context) =>
        new(context, new TestLedgerWriteLock());

    private static UserAccount CreateUser(string prefix)
    {
        var username = $"{prefix}_{Guid.NewGuid():N}"[..20];
        return new UserAccount { Username = username, NormalizedUsername = username.ToUpperInvariant() };
    }

    private static Ledger CreateLedger(Guid ownerId) => new()
    {
        Name = "Settlement test",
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
