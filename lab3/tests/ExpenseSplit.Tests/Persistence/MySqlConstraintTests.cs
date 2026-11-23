using ExpenseSplit.Domain.Auditing;
using ExpenseSplit.Domain.Common;
using ExpenseSplit.Domain.Expenses;
using ExpenseSplit.Domain.Identity;
using ExpenseSplit.Domain.Ledgers;
using ExpenseSplit.Domain.Settlements;
using ExpenseSplit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ExpenseSplit.Tests.Persistence;

[Collection(MySqlConstraintCollection.CollectionName)]
[Trait("Category", "Integration")]
public sealed class MySqlConstraintTests(MySqlConstraintFixture fixture)
{
    private const string TestProviderKey = "test-provider";

    [MySqlFact]
    public async Task UserAccount_NormalizedUsername_MustBeUnique()
    {
        await using var context = fixture.CreateContext();
        context.UserAccounts.Add(CreateUser("alice", "alice-normalized"));
        context.UserAccounts.Add(CreateUser("alice2", "alice-normalized"));

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [MySqlFact]
    public async Task UserAccount_ClosedUsernameCanBeReused()
    {
        await using var context = fixture.CreateContext();
        var closedAt = DateTime.UtcNow;
        var closedUser = CreateUser("alice", "alice-normalized");
        closedUser.Status = AccountStatus.Closed;
        closedUser.DeletionRequestedAtUtc = closedAt.AddMinutes(-1);
        closedUser.ClosedAtUtc = closedAt;
        var activeUser = CreateUser("alice", "alice-normalized");
        context.UserAccounts.AddRange(closedUser, activeUser);

        await context.SaveChangesAsync();

        Assert.Equal(2, await context.UserAccounts
            .CountAsync(x => x.NormalizedUsername == "alice-normalized"));
    }

    [MySqlFact]
    public async Task LedgerMembership_AllowsOnlyOneActiveMembershipPerLedgerAndUser()
    {
        await using var context = fixture.CreateContext();
        var user = CreateUser();
        var ledger = CreateLedger(user.Id);
        context.AddRange(user, ledger);
        await context.SaveChangesAsync();

        var firstMembership = CreateMembership(ledger.Id, user.Id);
        context.LedgerMemberships.Add(firstMembership);
        await context.SaveChangesAsync();

        firstMembership.Status = MembershipStatus.Inactive;
        firstMembership.LeftAtUtc = DateTime.UtcNow;
        await context.SaveChangesAsync();

        context.LedgerMemberships.Add(CreateMembership(ledger.Id, user.Id));
        await context.SaveChangesAsync();

        context.LedgerMemberships.Add(CreateMembership(ledger.Id, user.Id));

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }


    [MySqlFact]
    public async Task LedgerOwnershipTransfer_AllowsOnlyOnePendingTransfer()
    {
        await using var context = fixture.CreateContext();
        var (_, ledger, fromMembership) = await CreateLedgerMemberAsync(context);
        var targetUser = CreateUser();
        context.UserAccounts.Add(targetUser);
        await context.SaveChangesAsync();

        var toMembership = CreateMembership(ledger.Id, targetUser.Id);
        context.LedgerMemberships.Add(toMembership);
        await context.SaveChangesAsync();

        var requestedAt = DateTime.UtcNow;
        context.LedgerOwnershipTransfers.Add(new LedgerOwnershipTransfer
        {
            LedgerId = ledger.Id,
            FromMembershipId = fromMembership.Id,
            ToMembershipId = toMembership.Id,
            RequestedAtUtc = requestedAt,
            ExpiresAtUtc = requestedAt.AddDays(1)
        });
        await context.SaveChangesAsync();

        context.LedgerOwnershipTransfers.Add(new LedgerOwnershipTransfer
        {
            LedgerId = ledger.Id,
            FromMembershipId = fromMembership.Id,
            ToMembershipId = toMembership.Id,
            RequestedAtUtc = requestedAt,
            ExpiresAtUtc = requestedAt.AddDays(1)
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [MySqlFact]
    public async Task LedgerLifecycleHold_ReleasedStatus_RequiresReleaseFields()
    {
        await using var context = fixture.CreateContext();
        var (user, ledger, _) = await CreateLedgerMemberAsync(context);

        context.LedgerLifecycleHolds.Add(new LedgerLifecycleHold
        {
            LedgerId = ledger.Id,
            HoldType = LedgerLifecycleHoldType.Legal,
            Status = LedgerLifecycleHoldStatus.Released,
            Reason = "Invalid release state",
            CreatedByUserId = user.Id
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [MySqlFact]
    public async Task AuthBinding_AllowsOnlyOneActiveExternalIdentity()
    {
        await using var context = fixture.CreateContext();
        var first = CreateUser();
        var second = CreateUser();
        context.AddRange(first, second);
        await context.SaveChangesAsync();

        context.AuthBindings.Add(CreateActiveOAuthBinding(first.Id, "openid-1"));
        await context.SaveChangesAsync();

        context.AuthBindings.Add(CreateActiveOAuthBinding(second.Id, "openid-1"));

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [MySqlFact]
    public async Task AuthBinding_PasswordType_RequiresSecretHash()
    {
        await using var context = fixture.CreateContext();
        var user = CreateUser();
        context.UserAccounts.Add(user);
        await context.SaveChangesAsync();

        context.AuthBindings.Add(new AuthBinding
        {
            UserId = user.Id,
            AuthType = AuthTypes.Password,
            ProviderKey = AuthProviderKeys.Local,
            ExternalSubject = user.NormalizedUsername,
            SecretHash = null,
            Status = AuthBindingStatus.Active,
            VerifiedAtUtc = DateTime.UtcNow
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [MySqlFact]
    public async Task ExpenseEntry_Amount_MustBeAtLeastOneCent()
    {
        await using var context = fixture.CreateContext();
        var (_, ledger, membership) = await CreateLedgerMemberAsync(context);

        context.ExpenseEntries.Add(CreateEntry(ledger.Id, membership.Id, 0m));

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [MySqlFact]
    public async Task ExpensePayment_RejectsCrossLedgerMember()
    {
        await using var context = fixture.CreateContext();
        var (_, ledgerA, membershipA) = await CreateLedgerMemberAsync(context);
        var (_, _, membershipB) = await CreateLedgerMemberAsync(context);
        var entry = CreateEntry(ledgerA.Id, membershipA.Id, 10m);
        context.ExpenseEntries.Add(entry);
        await context.SaveChangesAsync();

        context.ExpensePayments.Add(new ExpensePayment
        {
            LedgerId = ledgerA.Id,
            EntryId = entry.Id,
            PayerMembershipId = membershipB.Id,
            Amount = 10m
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [MySqlFact]
    public async Task Ledger_DeletedStatus_RequiresDeletionFields()
    {
        await using var context = fixture.CreateContext();
        var user = CreateUser();
        context.UserAccounts.Add(user);
        await context.SaveChangesAsync();

        context.Ledgers.Add(new Ledger
        {
            Name = "Invalid deleted ledger",
            OwnerUserId = user.Id,
            Status = LedgerStatus.Deleted
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [MySqlFact]
    public async Task LedgerDeletionRequest_AllowsOnlyOnePendingRequest()
    {
        await using var context = fixture.CreateContext();
        var (user, ledger, _) = await CreateLedgerMemberAsync(context);
        var executeAfter = DateTime.UtcNow.AddDays(7);

        context.LedgerDeletionRequests.Add(new LedgerDeletionRequest
        {
            LedgerId = ledger.Id,
            RequestedByUserId = user.Id,
            ExecuteAfterUtc = executeAfter
        });
        await context.SaveChangesAsync();

        context.LedgerDeletionRequests.Add(new LedgerDeletionRequest
        {
            LedgerId = ledger.Id,
            RequestedByUserId = user.Id,
            ExecuteAfterUtc = executeAfter
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [MySqlFact]
    public async Task ApprovalRequest_TargetShape_MustMatchRequestType()
    {
        await using var context = fixture.CreateContext();
        var (_, ledger, membership) = await CreateLedgerMemberAsync(context);

        context.ApprovalRequests.Add(new ApprovalRequest
        {
            LedgerId = ledger.Id,
            EntryId = null,
            TargetMembershipId = membership.Id,
            ApplicantMembershipId = membership.Id,
            RequestType = ApprovalRequestType.ChangeMemberRemark
        });
        await context.SaveChangesAsync();

        context.ApprovalRequests.Add(new ApprovalRequest
        {
            LedgerId = ledger.Id,
            EntryId = null,
            TargetMembershipId = null,
            ApplicantMembershipId = membership.Id,
            RequestType = ApprovalRequestType.UpdateEntry
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [MySqlFact]
    public async Task ApprovalRequest_AllowsOnlyOnePendingRemarkChangePerMembership()
    {
        await using var context = fixture.CreateContext();
        var (_, ledger, membership) = await CreateLedgerMemberAsync(context);

        context.ApprovalRequests.Add(CreateRemarkApproval(ledger.Id, membership.Id));
        await context.SaveChangesAsync();

        context.ApprovalRequests.Add(CreateRemarkApproval(ledger.Id, membership.Id));

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [MySqlFact]
    public async Task ChangeRecord_ChangeNo_MustBeUniquePerEntry()
    {
        await using var context = fixture.CreateContext();
        var (user, ledger, membership) = await CreateLedgerMemberAsync(context);
        var entry = CreateEntry(ledger.Id, membership.Id, 10m);
        context.ExpenseEntries.Add(entry);
        await context.SaveChangesAsync();

        context.ChangeRecords.Add(CreateChangeRecord(ledger.Id, entry.Id, user.Id, 1));
        await context.SaveChangesAsync();

        context.ChangeRecords.Add(CreateChangeRecord(ledger.Id, entry.Id, user.Id, 1));

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [MySqlFact]
    public async Task SettlementReportEntry_Entry_MustBelongToOnlyOneReport()
    {
        await using var context = fixture.CreateContext();
        var (_, ledger, membership) = await CreateLedgerMemberAsync(context);
        var entry = CreateEntry(ledger.Id, membership.Id, 10m);
        var firstReport = CreateSettlementReport(ledger.Id, membership.Id, Guid.NewGuid().ToString("N"));
        var secondReport = CreateSettlementReport(ledger.Id, membership.Id, Guid.NewGuid().ToString("N"));

        context.AddRange(entry, firstReport, secondReport);
        await context.SaveChangesAsync();

        context.SettlementReportEntries.Add(new SettlementReportEntry
        {
            LedgerId = ledger.Id,
            ReportId = firstReport.Id,
            EntryId = entry.Id,
            AmountCents = 1000,
            EntryVersionAtSettlement = entry.Version
        });
        await context.SaveChangesAsync();

        context.SettlementReportEntries.Add(new SettlementReportEntry
        {
            LedgerId = ledger.Id,
            ReportId = secondReport.Id,
            EntryId = entry.Id,
            AmountCents = 1000,
            EntryVersionAtSettlement = entry.Version
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [MySqlFact]
    public async Task SettlementReport_IdempotencyKey_MustBeUniquePerLedger()
    {
        await using var context = fixture.CreateContext();
        var (_, ledger, membership) = await CreateLedgerMemberAsync(context);

        context.SettlementReports.Add(CreateSettlementReport(ledger.Id, membership.Id, "same-key"));
        await context.SaveChangesAsync();

        context.SettlementReports.Add(CreateSettlementReport(ledger.Id, membership.Id, "same-key"));

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [MySqlFact]
    public async Task SettlementTransfer_Amount_MustBePositive()
    {
        await using var context = fixture.CreateContext();
        var (_, ledger, debtorMembership) = await CreateLedgerMemberAsync(context);
        var creditorUser = CreateUser();
        context.UserAccounts.Add(creditorUser);
        await context.SaveChangesAsync();
        var creditorMembership = CreateMembership(ledger.Id, creditorUser.Id);
        context.LedgerMemberships.Add(creditorMembership);
        await context.SaveChangesAsync();

        var report = CreateSettlementReport(ledger.Id, debtorMembership.Id, Guid.NewGuid().ToString("N"));
        context.SettlementReports.Add(report);
        await context.SaveChangesAsync();

        context.SettlementTransfers.Add(new SettlementTransfer
        {
            LedgerId = ledger.Id,
            ReportId = report.Id,
            DebtorMembershipId = debtorMembership.Id,
            CreditorMembershipId = creditorMembership.Id,
            AmountCents = 0
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [MySqlFact]
    public async Task UserAccount_Delete_IsRestrictedWhenUserOwnsLedger()
    {
        await using var context = fixture.CreateContext();
        var user = CreateUser();
        context.UserAccounts.Add(user);
        await context.SaveChangesAsync();

        var ledger = CreateLedger(user.Id);
        context.Ledgers.Add(ledger);
        await context.SaveChangesAsync();

        await Assert.ThrowsAsync<MySql.Data.MySqlClient.MySqlException>(() =>
            context.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM user_accounts WHERE Id = {user.Id}"));
    }

    [MySqlFact]
    public async Task LedgerDelete_CascadesBusinessAndAuditDataButKeepsPurgeRecord()
    {
        await using var context = fixture.CreateContext();
        var (user, ledger, membership) = await CreateLedgerMemberAsync(context);
        var entry = CreateEntry(ledger.Id, membership.Id, 10m);
        context.ExpenseEntries.Add(entry);
        await context.SaveChangesAsync();

        context.AuditLogs.Add(new AuditLog
        {
            LedgerId = ledger.Id,
            ActorUserId = user.Id,
            Action = LedgerActionType.DeleteLedger,
            TargetType = nameof(Ledger),
            TargetId = ledger.Id,
            Result = OperationResult.Succeeded,
            RequestId = Guid.NewGuid().ToString("N")
        });
        context.LedgerPurgeRecords.Add(new LedgerPurgeRecord
        {
            LedgerIdSnapshot = ledger.Id,
            PurgedBy = "integration-test",
            RequestId = Guid.NewGuid().ToString("N"),
            RetentionPolicyVersion = "test-v1",
            DeletedRowCounts = "{}",
            Result = "Succeeded"
        });
        await context.SaveChangesAsync();

        context.Ledgers.Remove(ledger);
        await context.SaveChangesAsync();

        await using var verify = fixture.CreateContext();
        Assert.False(await verify.ExpenseEntries.AnyAsync(x => x.LedgerId == ledger.Id));
        Assert.False(await verify.LedgerMemberships.AnyAsync(x => x.LedgerId == ledger.Id));
        Assert.False(await verify.AuditLogs.AnyAsync(x => x.LedgerId == ledger.Id));
        Assert.True(await verify.LedgerPurgeRecords.AnyAsync(x => x.LedgerIdSnapshot == ledger.Id));
    }

    private static async Task<(UserAccount User, Ledger Ledger, LedgerMembership Membership)> CreateLedgerMemberAsync(
        ExpenseSplitDbContext context)
    {
        var user = CreateUser();
        var ledger = CreateLedger(user.Id);
        context.AddRange(user, ledger);
        await context.SaveChangesAsync();

        var membership = CreateMembership(ledger.Id, user.Id, LedgerRole.Owner);
        context.LedgerMemberships.Add(membership);
        await context.SaveChangesAsync();

        return (user, ledger, membership);
    }

    private static UserAccount CreateUser(string? username = null, string? normalizedUsername = null)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var actualUsername = username ?? $"user_{suffix}";
        return new UserAccount
        {
            Username = actualUsername,
            NormalizedUsername = normalizedUsername ?? actualUsername.ToUpperInvariant()
        };
    }

    private static Ledger CreateLedger(Guid ownerUserId)
    {
        return new Ledger
        {
            Name = $"Ledger {Guid.NewGuid():N}",
            OwnerUserId = ownerUserId
        };
    }

    private static LedgerMembership CreateMembership(
        Guid ledgerId,
        Guid userId,
        LedgerRole role = LedgerRole.Member)
    {
        return new LedgerMembership
        {
            LedgerId = ledgerId,
            UserId = userId,
            Role = role,
            Status = MembershipStatus.Active
        };
    }

    private static ExpenseEntry CreateEntry(Guid ledgerId, Guid membershipId, decimal amount)
    {
        return new ExpenseEntry
        {
            LedgerId = ledgerId,
            CreatorMembershipId = membershipId,
            Purpose = "Constraint test",
            OccurredAtUtc = DateTime.UtcNow,
            Category = PresetCategory.Other,
            Amount = amount
        };
    }

    private static ApprovalRequest CreateRemarkApproval(Guid ledgerId, Guid membershipId)
    {
        return new ApprovalRequest
        {
            LedgerId = ledgerId,
            EntryId = null,
            TargetMembershipId = membershipId,
            ApplicantMembershipId = membershipId,
            RequestType = ApprovalRequestType.ChangeMemberRemark,
            PayloadSnapshot = "{\"remark\":\"test\"}",
            Status = ApprovalStatus.Pending
        };
    }

    private static ChangeRecord CreateChangeRecord(
        Guid ledgerId,
        Guid entryId,
        Guid operatorUserId,
        long changeNo)
    {
        return new ChangeRecord
        {
            LedgerId = ledgerId,
            EntryId = entryId,
            OperatorUserId = operatorUserId,
            ChangeNo = changeNo,
            BeforeSnapshot = "{}",
            AfterSnapshot = "{\"amount\":1}"
        };
    }

    private static SettlementReport CreateSettlementReport(
        Guid ledgerId,
        Guid generatedByMembershipId,
        string idempotencyKey)
    {
        return new SettlementReport
        {
            LedgerId = ledgerId,
            GeneratedByMembershipId = generatedByMembershipId,
            IdempotencyKey = idempotencyKey,
            TotalAmountCents = 100
        };
    }

    private static AuthBinding CreateActiveOAuthBinding(Guid userId, string externalSubject)
    {
        return new AuthBinding
        {
            UserId = userId,
            AuthType = AuthTypes.OAuth,
            ProviderKey = TestProviderKey,
            ExternalSubject = externalSubject,
            Status = AuthBindingStatus.Active,
            VerifiedAtUtc = DateTime.UtcNow
        };
    }
}
