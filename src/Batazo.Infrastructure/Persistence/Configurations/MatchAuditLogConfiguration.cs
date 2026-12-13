using Batazo.Domain.Competitions;
using Batazo.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Batazo.Infrastructure.Persistence.Configurations;

public sealed class MatchAuditLogConfiguration : IEntityTypeConfiguration<MatchAuditLog>
{
    public void Configure(EntityTypeBuilder<MatchAuditLog> builder)
    {
        builder.ToTable("match_audit_logs");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.PreviousStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(a => a.NewStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(a => a.Source)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(a => a.PreviousKickoffAt).IsRequired();
        builder.Property(a => a.NewKickoffAt).IsRequired();
        builder.Property(a => a.OccurredAt).IsRequired();

        builder.HasIndex(a => new { a.MatchId, a.OccurredAt });

        builder.HasOne<Match>()
            .WithMany()
            .HasForeignKey(a => a.MatchId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(a => a.PerformedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
