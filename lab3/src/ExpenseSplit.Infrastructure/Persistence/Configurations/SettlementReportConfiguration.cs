using ExpenseSplit.Domain.Ledgers;
using ExpenseSplit.Domain.Settlements;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseSplit.Infrastructure.Persistence.Configurations;

internal sealed class SettlementReportConfiguration : IEntityTypeConfiguration<SettlementReport>
{
    public void Configure(EntityTypeBuilder<SettlementReport> builder)
    {
        builder.ToTable("settlement_reports");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.LedgerId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.IdempotencyKey).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.HasIndex(x => new { x.LedgerId, x.IdempotencyKey }).IsUnique();
        builder.HasIndex(x => new { x.LedgerId, x.GeneratedAtUtc });
        builder.HasIndex(x => new { x.LedgerId, x.GeneratedByMembershipId });
        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(x => x.LedgerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<LedgerMembership>()
            .WithMany()
            .HasForeignKey(x => new { x.LedgerId, x.GeneratedByMembershipId })
            .HasPrincipalKey(x => new { x.LedgerId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }
}
