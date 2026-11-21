using ExpenseSplit.Domain.Ledgers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseSplit.Infrastructure.Persistence.Configurations;

internal sealed class LedgerPurgeRecordConfiguration : IEntityTypeConfiguration<LedgerPurgeRecord>
{
    public void Configure(EntityTypeBuilder<LedgerPurgeRecord> builder)
    {
        builder.ToTable("ledger_purge_records");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.LedgerIdSnapshot).IsRequired();
        builder.Property(x => x.PurgedBy).HasMaxLength(128).IsRequired();
        builder.Property(x => x.RequestId).HasMaxLength(64).IsRequired();
        builder.Property(x => x.RetentionPolicyVersion).HasMaxLength(64).IsRequired();
        builder.Property(x => x.DeletedRowCounts).HasColumnType("json").IsRequired();
        builder.Property(x => x.Result).HasMaxLength(32).IsRequired();
        builder.HasIndex(x => new { x.LedgerIdSnapshot, x.PurgedAtUtc });
        builder.HasIndex(x => x.RequestId).IsUnique();
    }
}
