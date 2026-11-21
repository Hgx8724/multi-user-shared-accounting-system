using ExpenseSplit.Domain.Expenses;
using ExpenseSplit.Domain.Auditing;
using ExpenseSplit.Domain.Identity;
using ExpenseSplit.Domain.Ledgers;
using ExpenseSplit.Domain.Settlements;
using ExpenseSplit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace ExpenseSplit.Tests.Persistence;

public sealed class DatabaseModelTests
{
    [Fact]
    public void Model_ContainsAllCoreTables()
    {
        using var context = CreateContext();

        Assert.Equal(26, context.Model.GetEntityTypes().Count());
        Assert.Equal("ledger_memberships", context.Model.FindEntityType(typeof(LedgerMembership))!.GetTableName());
        Assert.Equal("expense_entries", context.Model.FindEntityType(typeof(ExpenseEntry))!.GetTableName());
        Assert.Equal("settlement_report_entries", context.Model.FindEntityType(typeof(SettlementReportEntry))!.GetTableName());
        Assert.Equal("settlement_transfers", context.Model.FindEntityType(typeof(SettlementTransfer))!.GetTableName());
        Assert.Equal("ledger_deletion_requests", context.Model.FindEntityType(typeof(LedgerDeletionRequest))!.GetTableName());
        Assert.Equal("ledger_lifecycle_holds", context.Model.FindEntityType(typeof(LedgerLifecycleHold))!.GetTableName());
        Assert.Equal("ledger_ownership_transfers", context.Model.FindEntityType(typeof(LedgerOwnershipTransfer))!.GetTableName());
        Assert.Equal("ledger_purge_records", context.Model.FindEntityType(typeof(LedgerPurgeRecord))!.GetTableName());
        Assert.Equal("account_lifecycle_events", context.Model.FindEntityType(typeof(AccountLifecycleEvent))!.GetTableName());
        Assert.Equal("auth_security_events", context.Model.FindEntityType(typeof(AuthSecurityEvent))!.GetTableName());
    }

    [Fact]
    public void Model_UsesMySqlAlignedColumnTypes()
    {
        using var context = CreateContext();
        var entryType = context.Model.FindEntityType(typeof(ExpenseEntry))!;

        Assert.Equal("char(36)", entryType.FindProperty(nameof(ExpenseEntry.Id))!.GetColumnType());
        Assert.Equal("datetime(6)", entryType.FindProperty(nameof(ExpenseEntry.OccurredAtUtc))!.GetColumnType());
        Assert.Equal(20, entryType.FindProperty(nameof(ExpenseEntry.Amount))!.GetPrecision());
        Assert.Equal(2, entryType.FindProperty(nameof(ExpenseEntry.Amount))!.GetScale());
    }

    [Fact]
    public void Model_SettlementTransfer_DoesNotPersistPaymentStatus()
    {
        using var context = CreateContext();
        var transferType = context.Model.FindEntityType(typeof(SettlementTransfer))!;

        Assert.Null(transferType.FindProperty("Status"));
    }

    [Fact]
    public void Model_UsesLedgerScopedCompositeForeignKeys()
    {
        using var context = CreateContext();
        var paymentType = context.Model.FindEntityType(typeof(ExpensePayment))!;
        var reportEntryType = context.Model.FindEntityType(typeof(SettlementReportEntry))!;
        var membershipType = context.Model.FindEntityType(typeof(LedgerMembership))!;

        var entryForeignKey = paymentType.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(ExpenseEntry));
        Assert.Equal(new[] { "LedgerId", "EntryId" }, entryForeignKey.Properties.Select(x => x.Name));
        Assert.Equal(new[] { "LedgerId", "Id" }, entryForeignKey.PrincipalKey.Properties.Select(x => x.Name));

        var reportForeignKey = reportEntryType.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(SettlementReport));
        Assert.Equal(new[] { "LedgerId", "ReportId" }, reportForeignKey.Properties.Select(x => x.Name));
        Assert.Contains(
            membershipType.GetKeys(),
            key => key.Properties.Select(x => x.Name).SequenceEqual(new[] { "LedgerId", "Id" }));
    }
    [Fact]
    public void Model_SupportsLogicalAccountClosure()
    {
        using var context = CreateContext();
        var designTimeModel = context.GetService<IDesignTimeModel>().Model;
        var accountType = designTimeModel.FindEntityType(typeof(UserAccount))!;
        var auditType = designTimeModel.FindEntityType(typeof(AuditLog))!;

        Assert.Null(accountType.FindProperty("CredentialHash"));
        Assert.Contains(
            accountType.GetCheckConstraints(),
            constraint => constraint.Name == "CK_user_accounts_closed_times");

        var actorForeignKey = auditType.GetForeignKeys()
            .Single(foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(UserAccount));

        Assert.Equal(DeleteBehavior.Restrict, actorForeignKey.DeleteBehavior);
    }

    [Fact]
    public void Model_SupportsLedgerDeletionWithCascadeConstraints()
    {
        using var context = CreateContext();
        var model = context.GetService<IDesignTimeModel>().Model;
        var entryType = model.FindEntityType(typeof(ExpenseEntry))!;
        var auditType = model.FindEntityType(typeof(AuditLog))!;
        var ledgerType = model.FindEntityType(typeof(Ledger))!;

        var ledgerForeignKey = entryType.GetForeignKeys()
            .Single(foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(Ledger));
        var creatorForeignKey = entryType.GetForeignKeys()
            .Single(foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(LedgerMembership));
        var auditLedgerForeignKey = auditType.GetForeignKeys()
            .Single(foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(Ledger));

        Assert.Equal(DeleteBehavior.Cascade, ledgerForeignKey.DeleteBehavior);
        Assert.Equal(DeleteBehavior.Cascade, creatorForeignKey.DeleteBehavior);
        Assert.Equal(DeleteBehavior.Cascade, auditLedgerForeignKey.DeleteBehavior);
        Assert.False(auditType.FindProperty(nameof(AuditLog.LedgerId))!.IsNullable);
        Assert.Null(auditType.FindProperty("LedgerIdSnapshot"));
        Assert.Contains(
            ledgerType.GetCheckConstraints(),
            constraint => constraint.Name == "CK_ledgers_deleted_fields");
    }

    [Fact]
    public void Model_SupportsMemberRemarkApproval()
    {
        using var context = CreateContext();
        var model = context.GetService<IDesignTimeModel>().Model;
        var approvalType = model.FindEntityType(typeof(ApprovalRequest))!;
        var membershipType = model.FindEntityType(typeof(LedgerMembership))!;

        Assert.True(approvalType.FindProperty(nameof(ApprovalRequest.EntryId))!.IsNullable);
        Assert.True(approvalType.FindProperty(nameof(ApprovalRequest.TargetMembershipId))!.IsNullable);
        Assert.False(approvalType.FindProperty(nameof(ApprovalRequest.LedgerId))!.IsNullable);
        Assert.Equal(500, membershipType.FindProperty(nameof(LedgerMembership.Remark))!.GetMaxLength());
        Assert.Contains(
            approvalType.GetCheckConstraints(),
            constraint => constraint.Name == "CK_approval_requests_target");
    }

    [Fact]
    public void Model_EnforcesCriticalUniqueIndexes()
    {
        using var context = CreateContext();

        AssertUniqueIndex<LedgerMembership>(
            context,
            nameof(LedgerMembership.LedgerId),
            "ActiveUserId");
        AssertUniqueIndex<ChangeRecord>(
            context,
            nameof(ChangeRecord.LedgerId),
            nameof(ChangeRecord.EntryId),
            nameof(ChangeRecord.ChangeNo));
        AssertUniqueIndex<LedgerDeletionRequest>(context, "PendingLedgerId");
        AssertUniqueIndex<LedgerOwnershipTransfer>(context, "PendingLedgerId");
        AssertUniqueIndex<AuthBinding>(context, "ActiveAuthType", "ActiveProviderKey", "ActiveExternalSubject");
        AssertUniqueIndex<ApprovalRequest>(context, "PendingMembershipId");
        AssertUniqueIndex<ApprovalRequest>(context, "PendingEntryId");
        AssertUniqueIndex<ExpenseSplitPlan>(
            context,
            nameof(ExpenseSplitPlan.EntryId));
        AssertUniqueIndex<SettlementReport>(
            context,
            nameof(SettlementReport.LedgerId),
            nameof(SettlementReport.IdempotencyKey));
        AssertUniqueIndex<SettlementReportEntry>(
            context,
            nameof(SettlementReportEntry.EntryId));
        AssertUniqueIndex<SettlementTransfer>(
            context,
            nameof(SettlementTransfer.LedgerId),
            nameof(SettlementTransfer.ReportId),
            nameof(SettlementTransfer.DebtorMembershipId),
            nameof(SettlementTransfer.CreditorMembershipId));
    }

    private static ExpenseSplitDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ExpenseSplitDbContext>()
            .UseMySQL("Server=localhost;Port=3306;Database=expense_split_test;User=test;Password=test;")
            .Options;

        return new ExpenseSplitDbContext(options);
    }

    private static void AssertUniqueIndex<TEntity>(ExpenseSplitDbContext context, params string[] propertyNames)
    {
        var entityType = context.Model.FindEntityType(typeof(TEntity))!;
        var index = entityType.GetIndexes().Single(candidate =>
            candidate.Properties.Select(property => property.Name).SequenceEqual(propertyNames));

        Assert.True(index.IsUnique);
    }
}
