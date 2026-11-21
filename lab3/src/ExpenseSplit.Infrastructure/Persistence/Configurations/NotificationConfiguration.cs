using ExpenseSplit.Domain.Auditing;
using ExpenseSplit.Domain.Expenses;
using ExpenseSplit.Domain.Identity;
using ExpenseSplit.Domain.Ledgers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseSplit.Infrastructure.Persistence.Configurations;

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.Content).HasMaxLength(1000).IsRequired();
        builder.HasIndex(x => new { x.RecipientUserId, x.ReadAtUtc, x.CreatedAtUtc });
        builder.HasIndex(x => new { x.LedgerId, x.EntryId });
        builder.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(x => x.RecipientUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(x => x.LedgerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ExpenseEntry>()
            .WithMany()
            .HasForeignKey(x => new { x.LedgerId, x.EntryId })
            .HasPrincipalKey(x => new { x.LedgerId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }
}
