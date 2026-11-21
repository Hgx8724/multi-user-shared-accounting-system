using ExpenseSplit.Domain.Expenses;
using ExpenseSplit.Domain.Ledgers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseSplit.Infrastructure.Persistence.Configurations;

internal sealed class ApprovalRequestConfiguration : IEntityTypeConfiguration<ApprovalRequest>
{
    public void Configure(EntityTypeBuilder<ApprovalRequest> builder)
    {
        builder.ToTable("approval_requests", table =>
        {
            table.HasCheckConstraint(
                "CK_approval_requests_target",
                "(`RequestType` = 'ChangeMemberRemark' AND `EntryId` IS NULL AND `TargetMembershipId` IS NOT NULL) OR (`RequestType` IN ('CreateEntry', 'UpdateEntry') AND `EntryId` IS NOT NULL AND `TargetMembershipId` IS NULL)");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.RequestType).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.PayloadSnapshot).HasColumnType("json").IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(x => x.ReviewRemark).HasMaxLength(500);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasIndex(x => new { x.LedgerId, x.EntryId, x.Status });
        builder.HasIndex(x => new { x.LedgerId, x.Status });
        builder.HasIndex(x => new { x.LedgerId, x.TargetMembershipId, x.Status });
        builder.Property<Guid?>("PendingEntryId")
            .HasComputedColumnSql("CASE WHEN `Status` = 'Pending' THEN `EntryId` ELSE NULL END", stored: true);
        builder.HasIndex("PendingEntryId")
            .IsUnique()
            .HasDatabaseName("UX_approval_requests_pending_entry");
        builder.Property<Guid?>("PendingMembershipId")
            .HasComputedColumnSql("CASE WHEN `Status` = 'Pending' AND `RequestType` = 'ChangeMemberRemark' THEN `TargetMembershipId` ELSE NULL END", stored: true);
        builder.HasIndex("PendingMembershipId")
            .IsUnique()
            .HasDatabaseName("UX_approval_requests_pending_membership");
        builder.HasIndex(x => new { x.LedgerId, x.ApplicantMembershipId });
        builder.HasIndex(x => new { x.LedgerId, x.ReviewerMembershipId });
        builder.HasOne<ExpenseEntry>()
            .WithMany()
            .HasForeignKey(x => new { x.LedgerId, x.EntryId })
            .HasPrincipalKey(x => new { x.LedgerId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(x => x.LedgerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<LedgerMembership>()
            .WithMany()
            .HasForeignKey(x => new { x.LedgerId, x.TargetMembershipId })
            .HasPrincipalKey(x => new { x.LedgerId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<LedgerMembership>()
            .WithMany()
            .HasForeignKey(x => new { x.LedgerId, x.ApplicantMembershipId })
            .HasPrincipalKey(x => new { x.LedgerId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<LedgerMembership>()
            .WithMany()
            .HasForeignKey(x => new { x.LedgerId, x.ReviewerMembershipId })
            .HasPrincipalKey(x => new { x.LedgerId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }
}
