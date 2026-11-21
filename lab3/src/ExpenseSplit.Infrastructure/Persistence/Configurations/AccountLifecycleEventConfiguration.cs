using ExpenseSplit.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseSplit.Infrastructure.Persistence.Configurations;

internal sealed class AccountLifecycleEventConfiguration : IEntityTypeConfiguration<AccountLifecycleEvent>
{
    public void Configure(EntityTypeBuilder<AccountLifecycleEvent> builder)
    {
        builder.ToTable("account_lifecycle_events");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.EventType).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.RequestId).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Result).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(x => x.Details).HasColumnType("json");
        builder.HasIndex(x => new { x.UserId, x.OccurredAtUtc });
        builder.HasIndex(x => new { x.ActorUserId, x.OccurredAtUtc });
        builder.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(x => x.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
