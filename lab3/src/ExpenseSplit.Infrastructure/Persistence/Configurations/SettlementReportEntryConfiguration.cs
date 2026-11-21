using ExpenseSplit.Domain.Expenses;
using ExpenseSplit.Domain.Settlements;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseSplit.Infrastructure.Persistence.Configurations;

internal sealed class SettlementReportEntryConfiguration : IEntityTypeConfiguration<SettlementReportEntry>
{
    public void Configure(EntityTypeBuilder<SettlementReportEntry> builder)
    {
        builder.ToTable("settlement_report_entries", table =>
        {
            table.HasCheckConstraint("CK_settlement_report_entries_amount_positive", "`AmountCents` > 0");
            table.HasCheckConstraint("CK_settlement_report_entries_version_nonnegative", "`EntryVersionAtSettlement` >= 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasIndex(x => new { x.LedgerId, x.ReportId });
        builder.HasIndex(x => x.EntryId).IsUnique();
        builder.HasOne<SettlementReport>()
            .WithMany()
            .HasForeignKey(x => new { x.LedgerId, x.ReportId })
            .HasPrincipalKey(x => new { x.LedgerId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ExpenseEntry>()
            .WithMany()
            .HasForeignKey(x => new { x.LedgerId, x.EntryId })
            .HasPrincipalKey(x => new { x.LedgerId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }
}
