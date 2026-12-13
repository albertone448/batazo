using Batazo.Domain.Competitions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Batazo.Infrastructure.Persistence.Configurations;

public sealed class CompetitionConfiguration : IEntityTypeConfiguration<Competition>
{
    public void Configure(EntityTypeBuilder<Competition> builder)
    {
        builder.ToTable("competitions");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name)
            .HasMaxLength(Competition.NameMaxLength)
            .IsRequired();

        builder.Property(c => c.Season)
            .HasMaxLength(Competition.SeasonMaxLength)
            .IsRequired();

        builder.Property(c => c.Source)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(c => c.ExternalProvider)
            .HasMaxLength(50);

        builder.Property(c => c.ExternalId)
            .HasMaxLength(100);

        builder.Property(c => c.IsArchived)
            .IsRequired();

        builder.Property(c => c.IsCustom)
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(c => c.CreatedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasMany(c => c.Teams)
            .WithOne()
            .HasForeignKey(ct => ct.CompetitionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(c => c.Teams)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(c => c.Matchdays)
            .WithOne()
            .HasForeignKey(md => md.CompetitionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(c => c.Matchdays)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(c => new { c.ExternalProvider, c.ExternalId })
            .IsUnique()
            .HasFilter("external_provider IS NOT NULL AND external_id IS NOT NULL");
    }
}
