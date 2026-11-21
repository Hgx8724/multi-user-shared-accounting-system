using ExpenseSplit.Domain.Expenses;
using ExpenseSplit.Domain.Ledgers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseSplit.Infrastructure.Persistence.Configurations;

internal sealed class ExpensePaymentConfiguration : IEntityTypeConfiguration<ExpensePayment>
{
    public void Configure(EntityTypeBuilder<ExpensePayment> builder)
    {
        builder.ToTable("expense_payments", table =>
            table.HasCheckConstraint("CK_expense_payments_amount_positive", "`Amount` > 0"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Amount).HasPrecision(20, 2);
        builder.HasIndex(x => new { x.LedgerId, x.EntryId, x.PayerMembershipId }).IsUnique();
        builder.HasIndex(x => new { x.LedgerId, x.PayerMembershipId });
        builder.HasOne<ExpenseEntry>()
            .WithMany()
            .HasForeignKey(x => new { x.LedgerId, x.EntryId })
            .HasPrincipalKey(x => new { x.LedgerId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<LedgerMembership>()
            .WithMany()
            .HasForeignKey(x => new { x.LedgerId, x.PayerMembershipId })
            .HasPrincipalKey(x => new { x.LedgerId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }
}
