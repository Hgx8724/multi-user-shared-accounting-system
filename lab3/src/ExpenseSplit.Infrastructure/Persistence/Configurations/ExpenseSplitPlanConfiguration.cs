using ExpenseSplit.Domain.Expenses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseSplit.Infrastructure.Persistence.Configurations;

internal sealed class ExpenseSplitPlanConfiguration : IEntityTypeConfiguration<ExpenseSplitPlan>
{
    public void Configure(EntityTypeBuilder<ExpenseSplitPlan> builder)
    {
        builder.ToTable("expense_split_plans", table =>
            table.HasCheckConstraint("CK_expense_split_plans_participants", "`ParticipantCount` > 0"));
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.LedgerId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.StrategyType).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.HasIndex(x => x.EntryId).IsUnique();
        builder.HasOne<ExpenseEntry>()
            .WithMany()
            .HasForeignKey(x => new { x.LedgerId, x.EntryId })
            .HasPrincipalKey(x => new { x.LedgerId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }
}
