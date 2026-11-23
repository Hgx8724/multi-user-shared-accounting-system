using ExpenseSplit.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseSplit.Infrastructure.Persistence.Configurations;

internal sealed class UserAccountConfiguration : IEntityTypeConfiguration<UserAccount>
{
    public void Configure(EntityTypeBuilder<UserAccount> builder)
    {
        builder.ToTable("user_accounts", table =>
        {
            table.HasCheckConstraint(
                "CK_user_accounts_closed_times",
                "`Status` <> 'Closed' OR (`DeletionRequestedAtUtc` IS NOT NULL AND `ClosedAtUtc` IS NOT NULL)");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Username).HasMaxLength(32).IsRequired();
        builder.Property(x => x.NormalizedUsername).HasMaxLength(32).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property<string?>("ActiveNormalizedUsername")
            .HasMaxLength(32)
            .HasComputedColumnSql(
                "CASE WHEN `Status` <> 'Closed' THEN `NormalizedUsername` ELSE NULL END",
                stored: true);
        builder.HasIndex("ActiveNormalizedUsername")
            .IsUnique()
            .HasDatabaseName("UX_user_accounts_active_normalized_username");
        builder.HasIndex(x => x.Status);
        builder.HasIndex(x => x.DeletionRequestedAtUtc);
    }
}
