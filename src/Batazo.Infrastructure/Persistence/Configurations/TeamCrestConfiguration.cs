using Batazo.Domain.Competitions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Batazo.Infrastructure.Persistence.Configurations;

public sealed class TeamCrestConfiguration : IEntityTypeConfiguration<TeamCrest>
{
    public void Configure(EntityTypeBuilder<TeamCrest> builder)
    {
        builder.ToTable("team_crests");

        builder.HasKey(c => c.TeamId);

        builder.Property(c => c.ContentType)
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(c => c.Data)
            .IsRequired();

        builder.Property(c => c.ETag)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(c => c.UpdatedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasOne<Team>()
            .WithOne()
            .HasForeignKey<TeamCrest>(c => c.TeamId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
