using ExpenseSplit.Domain.Auditing;
using ExpenseSplit.Domain.Expenses;
using ExpenseSplit.Domain.Identity;
using ExpenseSplit.Domain.Ledgers;
using ExpenseSplit.Domain.Settlements;
using Microsoft.EntityFrameworkCore;

namespace ExpenseSplit.Infrastructure.Persistence;

public sealed class ExpenseSplitDbContext(DbContextOptions<ExpenseSplitDbContext> options)
    : DbContext(options)
{
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<AuthBinding> AuthBindings => Set<AuthBinding>();
    public DbSet<AuthSession> AuthSessions => Set<AuthSession>();
    public DbSet<AuthSecurityEvent> AuthSecurityEvents => Set<AuthSecurityEvent>();
    public DbSet<AccountLifecycleEvent> AccountLifecycleEvents => Set<AccountLifecycleEvent>();
    public DbSet<Ledger> Ledgers => Set<Ledger>();
    public DbSet<LedgerMembership> LedgerMemberships => Set<LedgerMembership>();
    public DbSet<LedgerInvitation> LedgerInvitations => Set<LedgerInvitation>();
    public DbSet<LedgerDeletionRequest> LedgerDeletionRequests => Set<LedgerDeletionRequest>();
    public DbSet<LedgerLifecycleHold> LedgerLifecycleHolds => Set<LedgerLifecycleHold>();
    public DbSet<LedgerOwnershipTransfer> LedgerOwnershipTransfers => Set<LedgerOwnershipTransfer>();
    public DbSet<LedgerPurgeRecord> LedgerPurgeRecords => Set<LedgerPurgeRecord>();
    public DbSet<ExpenseEntry> ExpenseEntries => Set<ExpenseEntry>();
    public DbSet<ExpensePayment> ExpensePayments => Set<ExpensePayment>();
    public DbSet<ExpenseSplitPlan> ExpenseSplitPlans => Set<ExpenseSplitPlan>();
    public DbSet<SplitShare> SplitShares => Set<SplitShare>();
    public DbSet<ApprovalRequest> ApprovalRequests => Set<ApprovalRequest>();
    public DbSet<ChangeRecord> ChangeRecords => Set<ChangeRecord>();
    public DbSet<ExemptionRule> ExemptionRules => Set<ExemptionRule>();
    public DbSet<RoundingAllocationState> RoundingAllocationStates => Set<RoundingAllocationState>();
    public DbSet<SettlementReport> SettlementReports => Set<SettlementReport>();
    public DbSet<SettlementReportEntry> SettlementReportEntries => Set<SettlementReportEntry>();
    public DbSet<SettlementLine> SettlementLines => Set<SettlementLine>();
    public DbSet<SettlementTransfer> SettlementTransfers => Set<SettlementTransfer>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Guid>().HaveColumnType("char(36)");
        configurationBuilder.Properties<DateTime>().HaveColumnType("datetime(6)");
        configurationBuilder.Properties<decimal>().HavePrecision(20, 2);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ExpenseSplitDbContext).Assembly);
    }
}
