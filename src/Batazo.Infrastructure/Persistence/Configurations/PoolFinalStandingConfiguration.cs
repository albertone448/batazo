using Batazo.Domain.Pools;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Batazo.Infrastructure.Persistence.Configurations;

public sealed class PoolFinalStandingConfiguration : IEntityTypeConfiguration<PoolFinalStanding>
{
    public void Configure(EntityTypeBuilder<PoolFinalStanding> builder)
    {
        builder.ToTable("pool_final_standings");

        builder.HasKey(s => new { s.PoolId, s.UserId });

        builder.Property(s => s.Position).IsRequired();
        builder.Property(s => s.Username).HasMaxLength(256).IsRequired();
        builder.Property(s => s.Points).IsRequired();
        builder.Property(s => s.ExactCount).IsRequired();
        builder.Property(s => s.DifferenceCount).IsRequired();
        builder.Property(s => s.PredictedCount).IsRequired();

        builder.HasIndex(s => new { s.PoolId, s.Position });

        builder.HasOne<Pool>()
            .WithMany()
            .HasForeignKey(s => s.PoolId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
