using Batazo.Domain.Competitions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Batazo.Infrastructure.Persistence.Configurations;

public sealed class CompetitionTeamConfiguration : IEntityTypeConfiguration<CompetitionTeam>
{
    public void Configure(EntityTypeBuilder<CompetitionTeam> builder)
    {
        builder.ToTable("competition_teams");

        builder.HasKey(ct => new { ct.CompetitionId, ct.TeamId });

        builder.Property(ct => ct.TeamCode)
            .HasMaxLength(Team.CodeMaxLength)
            .IsRequired();

        builder.HasOne(ct => ct.Team)
            .WithMany()
            .HasForeignKey(ct => ct.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(ct => new { ct.CompetitionId, ct.TeamCode })
            .IsUnique();
    }
}
