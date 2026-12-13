using Batazo.Domain.Competitions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Batazo.Infrastructure.Persistence.Configurations;

public sealed class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> builder)
    {
        builder.ToTable("teams");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Name)
            .HasMaxLength(Team.NameMaxLength)
            .IsRequired();

        builder.Property(t => t.Code)
            .HasMaxLength(Team.CodeMaxLength)
            .IsRequired();

        builder.Property(t => t.Color)
            .HasMaxLength(7)
            .IsRequired();

        builder.Property(t => t.ExternalProvider)
            .HasMaxLength(50);

        builder.Property(t => t.ExternalId)
            .HasMaxLength(100);

        builder.Property(t => t.CrestETag)
            .HasMaxLength(64);

        builder.HasOne<Competition>()
            .WithMany()
            .HasForeignKey(t => t.OwnerCompetitionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(t => t.OwnerCompetitionId);

        builder.Property(t => t.IsArchived)
            .IsRequired();

        builder.Property(t => t.CreatedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasIndex(t => new { t.ExternalProvider, t.ExternalId })
            .IsUnique()
            .HasFilter("external_provider IS NOT NULL AND external_id IS NOT NULL");
    }
}
