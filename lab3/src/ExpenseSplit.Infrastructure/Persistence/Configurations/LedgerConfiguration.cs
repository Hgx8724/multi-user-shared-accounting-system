using ExpenseSplit.Domain.Identity;
using ExpenseSplit.Domain.Ledgers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseSplit.Infrastructure.Persistence.Configurations;

internal sealed class LedgerConfiguration : IEntityTypeConfiguration<Ledger>
{
    public void Configure(EntityTypeBuilder<Ledger> builder)
    {
        builder.ToTable("ledgers", table =>
        {
            table.HasCheckConstraint(
                "CK_ledgers_pending_deletion_fields",
                "`Status` <> 'PendingDeletion' OR (`DeletionRequestedAtUtc` IS NOT NULL AND `DeletionRequestedByUserId` IS NOT NULL AND `DeletionScheduledAtUtc` IS NOT NULL)");
            table.HasCheckConstraint(
                "CK_ledgers_deleted_fields",
                "`Status` <> 'Deleted' OR (`DeletedAtUtc` IS NOT NULL AND `DeletedByUserId` IS NOT NULL AND `RetentionUntilUtc` IS NOT NULL)");
            table.HasCheckConstraint(
                "CK_ledgers_retention_after_deletion",
                "`DeletedAtUtc` IS NULL OR `RetentionUntilUtc` IS NULL OR `RetentionUntilUtc` > `DeletedAtUtc`");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(24).IsRequired();
        builder.Property(x => x.DeletionReason).HasMaxLength(500);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasIndex(x => x.OwnerUserId);
        builder.HasIndex(x => x.Status);
        builder.HasIndex(x => x.DeletionRequestedByUserId);
        builder.HasIndex(x => x.DeletedByUserId);
        builder.HasIndex(x => x.RetentionUntilUtc);
        builder.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(x => x.OwnerUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(x => x.DeletionRequestedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(x => x.DeletedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
