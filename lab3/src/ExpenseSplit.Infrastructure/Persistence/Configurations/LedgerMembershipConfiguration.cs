using ExpenseSplit.Domain.Identity;
using ExpenseSplit.Domain.Ledgers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseSplit.Infrastructure.Persistence.Configurations;

internal sealed class LedgerMembershipConfiguration : IEntityTypeConfiguration<LedgerMembership>
{
    public void Configure(EntityTypeBuilder<LedgerMembership> builder)
    {
        builder.ToTable("ledger_memberships", table =>
        {
            table.HasCheckConstraint(
                "CK_ledger_memberships_active_period",
                "`Status` <> 'Active' OR `LeftAtUtc` IS NULL");
            table.HasCheckConstraint(
                "CK_ledger_memberships_inactive_period",
                "`Status` <> 'Inactive' OR `LeftAtUtc` IS NOT NULL");
            table.HasCheckConstraint(
                "CK_ledger_memberships_period_order",
                "`LeftAtUtc` IS NULL OR `LeftAtUtc` >= `JoinedAtUtc`");
        });
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.LedgerId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(x => x.Role).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(x => x.Remark).HasMaxLength(500);
        builder.Property<Guid?>("ActiveUserId")
            .HasComputedColumnSql("CASE WHEN `Status` = 'Active' THEN `UserId` ELSE NULL END", stored: true);
        builder.HasIndex("LedgerId", "ActiveUserId")
            .IsUnique()
            .HasDatabaseName("UX_ledger_memberships_active_user");
        builder.HasIndex(x => new { x.LedgerId, x.UserId, x.JoinedAtUtc });
        builder.HasIndex(x => x.UserId);
        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(x => x.LedgerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
