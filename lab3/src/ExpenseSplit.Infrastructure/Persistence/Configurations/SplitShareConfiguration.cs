using ExpenseSplit.Domain.Expenses;
using ExpenseSplit.Domain.Ledgers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseSplit.Infrastructure.Persistence.Configurations;

internal sealed class SplitShareConfiguration : IEntityTypeConfiguration<SplitShare>
{
    public void Configure(EntityTypeBuilder<SplitShare> builder)
    {
        builder.ToTable("split_shares", table =>
            table.HasCheckConstraint("CK_split_shares_amount_nonnegative", "`AmountCents` >= 0"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasIndex(x => new { x.LedgerId, x.SplitPlanId, x.MembershipId }).IsUnique();
        builder.HasIndex(x => new { x.LedgerId, x.MembershipId });
        builder.HasOne<ExpenseSplitPlan>()
            .WithMany()
            .HasForeignKey(x => new { x.LedgerId, x.SplitPlanId })
            .HasPrincipalKey(x => new { x.LedgerId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<LedgerMembership>()
            .WithMany()
            .HasForeignKey(x => new { x.LedgerId, x.MembershipId })
            .HasPrincipalKey(x => new { x.LedgerId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }
}
