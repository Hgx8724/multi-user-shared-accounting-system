using ExpenseSplit.Domain.Expenses;
using ExpenseSplit.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseSplit.Infrastructure.Persistence.Configurations;

internal sealed class ChangeRecordConfiguration : IEntityTypeConfiguration<ChangeRecord>
{
    public void Configure(EntityTypeBuilder<ChangeRecord> builder)
    {
        builder.ToTable("change_records");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.BeforeSnapshot).HasColumnType("json").IsRequired();
        builder.Property(x => x.AfterSnapshot).HasColumnType("json").IsRequired();
        builder.HasIndex(x => new { x.LedgerId, x.EntryId, x.ChangeNo }).IsUnique();
        builder.HasIndex(x => x.OperatorUserId);
        builder.HasOne<ExpenseEntry>()
            .WithMany()
            .HasForeignKey(x => new { x.LedgerId, x.EntryId })
            .HasPrincipalKey(x => new { x.LedgerId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(x => x.OperatorUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
