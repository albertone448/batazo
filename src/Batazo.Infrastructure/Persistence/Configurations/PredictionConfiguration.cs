using Batazo.Domain.Competitions;
using Batazo.Domain.Pools;
using Batazo.Domain.Predictions;
using Batazo.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Batazo.Infrastructure.Persistence.Configurations;

public sealed class PredictionConfiguration : IEntityTypeConfiguration<Prediction>
{
    public void Configure(EntityTypeBuilder<Prediction> builder)
    {
        builder.ToTable("predictions", t =>
        {
            t.HasCheckConstraint(
                "ck_predictions_goals_range",
                "home_goals >= 0 AND home_goals <= 20 AND away_goals >= 0 AND away_goals <= 20");
        });

        builder.HasKey(p => p.Id);

        builder.Property(p => p.HomeGoals).IsRequired();
        builder.Property(p => p.AwayGoals).IsRequired();
        builder.Property(p => p.HitType).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.UpdatedAt).IsRequired();

        builder.HasIndex(p => new { p.UserId, p.PoolId, p.MatchId })
            .IsUnique();

        builder.HasIndex(p => new { p.PoolId, p.MatchId });
        builder.HasIndex(p => p.MatchId);

        builder.HasOne<Pool>()
            .WithMany()
            .HasForeignKey(p => p.PoolId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Match>()
            .WithMany()
            .HasForeignKey(p => p.MatchId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
