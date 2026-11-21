using ExpenseSplit.Domain.Ledgers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseSplit.Infrastructure.Persistence.Configurations;

internal sealed class LedgerOwnershipTransferConfiguration : IEntityTypeConfiguration<LedgerOwnershipTransfer>
{
    public void Configure(EntityTypeBuilder<LedgerOwnershipTransfer> builder)
    {
        builder.ToTable("ledger_ownership_transfers", table =>
        {
            table.HasCheckConstraint(
                "CK_ledger_ownership_transfers_resolved_state",
                "(`Status` = 'Pending' AND `ResolvedAtUtc` IS NULL) OR (`Status` <> 'Pending' AND `ResolvedAtUtc` IS NOT NULL)");
            table.HasCheckConstraint(
                "CK_ledger_ownership_transfers_distinct_members",
                "`FromMembershipId` <> `ToMembershipId`");
            table.HasCheckConstraint(
                "CK_ledger_ownership_transfers_expiry_order",
                "`ExpiresAtUtc` > `RequestedAtUtc`");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property<Guid?>("PendingLedgerId")
            .HasComputedColumnSql("CASE WHEN `Status` = 'Pending' THEN `LedgerId` ELSE NULL END", stored: true);
        builder.HasIndex("PendingLedgerId")
            .IsUnique()
            .HasDatabaseName("UX_ledger_ownership_transfers_pending");
        builder.HasIndex(x => new { x.LedgerId, x.Status });
        builder.HasIndex(x => new { x.LedgerId, x.FromMembershipId });
        builder.HasIndex(x => new { x.LedgerId, x.ToMembershipId });
        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(x => x.LedgerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<LedgerMembership>()
            .WithMany()
            .HasForeignKey(x => new { x.LedgerId, x.FromMembershipId })
            .HasPrincipalKey(x => new { x.LedgerId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<LedgerMembership>()
            .WithMany()
            .HasForeignKey(x => new { x.LedgerId, x.ToMembershipId })
            .HasPrincipalKey(x => new { x.LedgerId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }
}
