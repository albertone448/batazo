using Batazo.Domain.Competitions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Batazo.Infrastructure.Persistence.Configurations;

public sealed class MatchConfiguration : IEntityTypeConfiguration<Match>
{
    public void Configure(EntityTypeBuilder<Match> builder)
    {
        builder.ToTable("matches", table =>
        {
            table.HasCheckConstraint("ck_matches_distinct_teams", "home_team_id <> away_team_id");
            table.HasCheckConstraint(
                "ck_matches_non_negative_scores",
                "(home_score IS NULL OR home_score >= 0) AND (away_score IS NULL OR away_score >= 0)");
        });

        builder.HasKey(m => m.Id);

        builder.Property(m => m.KickoffAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(m => m.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(m => m.HasStarted)
            .IsRequired();

        builder.Property(m => m.IsManualOverride)
            .IsRequired();

        builder.Property(m => m.ExternalProvider)
            .HasMaxLength(50);

        builder.Property(m => m.ExternalId)
            .HasMaxLength(100);

        builder.Property(m => m.Version)
            .IsRowVersion();

        builder.HasOne<Competition>()
            .WithMany()
            .HasForeignKey(m => m.CompetitionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Matchday>()
            .WithMany()
            .HasForeignKey(m => m.MatchdayId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Team>()
            .WithMany()
            .HasForeignKey(m => m.HomeTeamId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Team>()
            .WithMany()
            .HasForeignKey(m => m.AwayTeamId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(m => new { m.CompetitionId, m.KickoffAt });

        builder.HasIndex(m => new { m.ExternalProvider, m.ExternalId })
            .IsUnique()
            .HasFilter("external_provider IS NOT NULL AND external_id IS NOT NULL");
    }
}
