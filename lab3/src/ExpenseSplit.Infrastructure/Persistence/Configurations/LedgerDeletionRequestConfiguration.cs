using ExpenseSplit.Domain.Identity;
using ExpenseSplit.Domain.Ledgers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseSplit.Infrastructure.Persistence.Configurations;

internal sealed class LedgerDeletionRequestConfiguration : IEntityTypeConfiguration<LedgerDeletionRequest>
{
    public void Configure(EntityTypeBuilder<LedgerDeletionRequest> builder)
    {
        builder.ToTable("ledger_deletion_requests");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(500);
        builder.Property(x => x.IdempotencyKey).HasMaxLength(64);
        builder.Property(x => x.CancellationIdempotencyKey).HasMaxLength(64);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasIndex(x => new { x.LedgerId, x.RequestedByUserId, x.IdempotencyKey })
            .IsUnique()
            .HasDatabaseName("UX_ledger_deletion_requests_idempotency");
        builder.HasIndex(x => new { x.LedgerId, x.RequestedByUserId, x.CancellationIdempotencyKey })
            .IsUnique()
            .HasDatabaseName("UX_ledger_deletion_requests_cancellation_idempotency");
        builder.Property<Guid?>("PendingLedgerId")
            .HasComputedColumnSql("CASE WHEN `Status` = 'Pending' THEN `LedgerId` ELSE NULL END", stored: true);
        builder.HasIndex("PendingLedgerId")
            .IsUnique()
            .HasDatabaseName("UX_ledger_deletion_requests_pending");
        builder.HasIndex(x => new { x.LedgerId, x.Status });
        builder.HasIndex(x => x.RequestedByUserId);
        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(x => x.LedgerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(x => x.RequestedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
