using Batazo.Domain.Competitions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Batazo.Infrastructure.Persistence.Configurations;

public sealed class MatchdayConfiguration : IEntityTypeConfiguration<Matchday>
{
    public void Configure(EntityTypeBuilder<Matchday> builder)
    {
        builder.ToTable("matchdays");

        builder.HasKey(md => md.Id);

        builder.Property(md => md.Order)
            .IsRequired();

        builder.Property(md => md.Name)
            .HasMaxLength(Matchday.NameMaxLength)
            .IsRequired();

        builder.Property(md => md.IsSpecial)
            .IsRequired();

        builder.HasIndex(md => new { md.CompetitionId, md.Order })
            .IsUnique();
    }
}
