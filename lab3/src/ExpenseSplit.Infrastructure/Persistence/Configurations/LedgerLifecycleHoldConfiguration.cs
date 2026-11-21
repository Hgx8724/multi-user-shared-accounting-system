using ExpenseSplit.Domain.Identity;
using ExpenseSplit.Domain.Ledgers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseSplit.Infrastructure.Persistence.Configurations;

internal sealed class LedgerLifecycleHoldConfiguration : IEntityTypeConfiguration<LedgerLifecycleHold>
{
    public void Configure(EntityTypeBuilder<LedgerLifecycleHold> builder)
    {
        builder.ToTable("ledger_lifecycle_holds", table =>
        {
            table.HasCheckConstraint(
                "CK_ledger_lifecycle_holds_active_release",
                "`Status` <> 'Active' OR (`ReleasedAtUtc` IS NULL AND `ReleasedByUserId` IS NULL)");
            table.HasCheckConstraint(
                "CK_ledger_lifecycle_holds_released_fields",
                "`Status` <> 'Released' OR (`ReleasedAtUtc` IS NOT NULL AND `ReleasedByUserId` IS NOT NULL)");
            table.HasCheckConstraint(
                "CK_ledger_lifecycle_holds_expiry_order",
                "`ExpiresAtUtc` IS NULL OR `ExpiresAtUtc` > `CreatedAtUtc`");
            table.HasCheckConstraint(
                "CK_ledger_lifecycle_holds_release_order",
                "`ReleasedAtUtc` IS NULL OR `ReleasedAtUtc` >= `CreatedAtUtc`");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.HoldType).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasIndex(x => new { x.LedgerId, x.Status, x.ExpiresAtUtc });
        builder.HasIndex(x => x.CreatedByUserId);
        builder.HasIndex(x => x.ReleasedByUserId);
        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(x => x.LedgerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(x => x.ReleasedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
