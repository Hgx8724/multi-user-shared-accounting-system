using ExpenseSplit.Domain.Auditing;
using ExpenseSplit.Domain.Identity;
using ExpenseSplit.Domain.Ledgers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseSplit.Infrastructure.Persistence.Configurations;

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("audit_logs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Action).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.TargetType).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Result).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(x => x.RequestId).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Details).HasColumnType("json");
        builder.HasIndex(x => new { x.LedgerId, x.CreatedAtUtc });
        builder.HasIndex(x => new { x.ActorUserId, x.CreatedAtUtc });
        builder.HasIndex(x => new { x.TargetType, x.TargetId });
        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(x => x.LedgerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(x => x.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
