using ExpenseSplit.Domain.Ledgers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseSplit.Infrastructure.Persistence.Configurations;

internal sealed class LedgerInvitationConfiguration : IEntityTypeConfiguration<LedgerInvitation>
{
    public void Configure(EntityTypeBuilder<LedgerInvitation> builder)
    {
        builder.ToTable("ledger_invitations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.InviteCodeHash).HasMaxLength(128).IsRequired();
        builder.Property(x => x.Role).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.HasIndex(x => x.InviteCodeHash).IsUnique();
        builder.HasIndex(x => new { x.LedgerId, x.ExpiresAtUtc });
        builder.HasIndex(x => new { x.LedgerId, x.InvitedByMembershipId });
        builder.HasOne<Ledger>()
            .WithMany()
            .HasForeignKey(x => x.LedgerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<LedgerMembership>()
            .WithMany()
            .HasForeignKey(x => new { x.LedgerId, x.InvitedByMembershipId })
            .HasPrincipalKey(x => new { x.LedgerId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }
}
