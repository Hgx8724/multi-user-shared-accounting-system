using ExpenseSplit.Domain.Ledgers;
using ExpenseSplit.Domain.Settlements;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseSplit.Infrastructure.Persistence.Configurations;

internal sealed class SettlementTransferConfiguration : IEntityTypeConfiguration<SettlementTransfer>
{
    public void Configure(EntityTypeBuilder<SettlementTransfer> builder)
    {
        builder.ToTable("settlement_transfers", table =>
            table.HasCheckConstraint("CK_settlement_transfers_amount_positive", "`AmountCents` > 0"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Currency).HasMaxLength(3).IsFixedLength().IsRequired();
        builder.HasIndex(x => new { x.LedgerId, x.ReportId, x.DebtorMembershipId, x.CreditorMembershipId })
            .IsUnique()
            .HasDatabaseName("UX_settlement_transfers_report_parties");
        builder.HasIndex(x => new { x.LedgerId, x.DebtorMembershipId });
        builder.HasIndex(x => new { x.LedgerId, x.CreditorMembershipId });
        builder.HasOne<SettlementReport>()
            .WithMany()
            .HasForeignKey(x => new { x.LedgerId, x.ReportId })
            .HasPrincipalKey(x => new { x.LedgerId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<LedgerMembership>()
            .WithMany()
            .HasForeignKey(x => new { x.LedgerId, x.DebtorMembershipId })
            .HasPrincipalKey(x => new { x.LedgerId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<LedgerMembership>()
            .WithMany()
            .HasForeignKey(x => new { x.LedgerId, x.CreditorMembershipId })
            .HasPrincipalKey(x => new { x.LedgerId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }
}
