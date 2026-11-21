using ExpenseSplit.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseSplit.Infrastructure.Persistence.Configurations;

internal sealed class AuthSecurityEventConfiguration : IEntityTypeConfiguration<AuthSecurityEvent>
{
    public void Configure(EntityTypeBuilder<AuthSecurityEvent> builder)
    {
        builder.ToTable("auth_security_events");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.EventType).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.RequestId).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Result).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(x => x.FailureReason).HasMaxLength(128);
        builder.Property(x => x.PrincipalHash).HasMaxLength(128);
        builder.Property(x => x.IpAddress).HasMaxLength(45);
        builder.Property(x => x.UserAgent).HasMaxLength(512);
        builder.Property(x => x.MetadataJson).HasColumnType("json");
        builder.HasIndex(x => new { x.UserId, x.OccurredAtUtc });
        builder.HasIndex(x => new { x.AuthBindingId, x.OccurredAtUtc });
        builder.HasIndex(x => new { x.ActorUserId, x.OccurredAtUtc });
        builder.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AuthBinding>()
            .WithMany()
            .HasForeignKey(x => x.AuthBindingId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(x => x.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
