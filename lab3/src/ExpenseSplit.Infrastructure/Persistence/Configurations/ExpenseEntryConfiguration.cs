using ExpenseSplit.Domain.Expenses;
using ExpenseSplit.Domain.Ledgers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseSplit.Infrastructure.Persistence.Configurations;

internal sealed class ExpenseEntryConfiguration : IEntityTypeConfiguration<ExpenseEntry>
{
    public void Configure(EntityTypeBuilder<ExpenseEntry> builder)
    {
        builder.ToTable("expense_entries", table =>
            table.HasCheckConstraint("CK_expense_entries_amount_min", "`Amount` >= 0.01"));
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.LedgerId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Purpose).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Category).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(20, 2);
        builder.Property(x => x.Remark).HasMaxLength(500);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasIndex(x => new { x.LedgerId, x.OccurredAtUtc });
        builder.HasIndex(x => new { x.LedgerId, x.Status });
        builder.HasIndex(x => new { x.LedgerId, x.CreatorMembershipId });
        builder.HasIndex(x => new { x.LedgerId, x.CorrectionOfEntryId });
        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(x => x.LedgerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<LedgerMembership>()
            .WithMany()
            .HasForeignKey(x => new { x.LedgerId, x.CreatorMembershipId })
            .HasPrincipalKey(x => new { x.LedgerId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ExpenseEntry>()
            .WithMany()
            .HasForeignKey(x => new { x.LedgerId, x.CorrectionOfEntryId })
            .HasPrincipalKey(x => new { x.LedgerId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }
}
