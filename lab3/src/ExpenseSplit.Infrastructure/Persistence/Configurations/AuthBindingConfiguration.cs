using ExpenseSplit.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseSplit.Infrastructure.Persistence.Configurations;

internal sealed class AuthBindingConfiguration : IEntityTypeConfiguration<AuthBinding>
{
    public void Configure(EntityTypeBuilder<AuthBinding> builder)
    {
        builder.ToTable("auth_bindings", table =>
        {
            table.HasCheckConstraint(
                "CK_auth_bindings_active_verified",
                "`Status` <> 'Active' OR `VerifiedAtUtc` IS NOT NULL");
            table.HasCheckConstraint(
                "CK_auth_bindings_revoked_time",
                "`Status` <> 'Revoked' OR `UnboundAtUtc` IS NOT NULL");
            table.HasCheckConstraint(
                "CK_auth_bindings_unbound_after_bound",
                "`UnboundAtUtc` IS NULL OR `UnboundAtUtc` >= `BoundAtUtc`");
            table.HasCheckConstraint(
                "CK_auth_bindings_password_secret",
                $"`AuthType` <> '{AuthTypes.Password}' OR `SecretHash` IS NOT NULL");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.AuthType).HasMaxLength(32).IsRequired();
        builder.Property(x => x.ProviderKey).HasMaxLength(64).IsRequired();
        builder.Property(x => x.ExternalSubject).HasMaxLength(255).IsRequired();
        builder.Property(x => x.SecretHash).HasMaxLength(255);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.MetadataJson).HasColumnType("json");
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property<string?>("ActiveAuthType")
            .HasComputedColumnSql("CASE WHEN `Status` = 'Active' THEN `AuthType` ELSE NULL END", stored: true);
        builder.Property<string?>("ActiveProviderKey")
            .HasComputedColumnSql("CASE WHEN `Status` = 'Active' THEN `ProviderKey` ELSE NULL END", stored: true);
        builder.Property<string?>("ActiveExternalSubject")
            .HasComputedColumnSql("CASE WHEN `Status` = 'Active' THEN `ExternalSubject` ELSE NULL END", stored: true);
        builder.HasIndex("ActiveAuthType", "ActiveProviderKey", "ActiveExternalSubject")
            .IsUnique()
            .HasDatabaseName("UX_auth_bindings_active_identity");
        builder.HasIndex(x => x.UserId);
        builder.HasIndex(x => new { x.UserId, x.Status });
        builder.HasIndex(x => x.LastUsedAtUtc);
        builder.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(x => x.UnboundByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
