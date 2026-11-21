using ExpenseSplit.Domain.Expenses;
using ExpenseSplit.Domain.Identity;
using ExpenseSplit.Domain.Ledgers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseSplit.Infrastructure.Persistence.Configurations;

internal sealed class RoundingAllocationStateConfiguration : IEntityTypeConfiguration<RoundingAllocationState>
{
    public void Configure(EntityTypeBuilder<RoundingAllocationState> builder)
    {
        builder.ToTable("rounding_allocation_states");
        builder.HasKey(x => new { x.LedgerId, x.UserId });
        builder.Property(x => x.Numerator).HasColumnType("longtext").IsRequired();
        builder.Property(x => x.Denominator).HasColumnType("longtext").IsRequired();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasIndex(x => x.UserId);
        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(x => x.LedgerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
