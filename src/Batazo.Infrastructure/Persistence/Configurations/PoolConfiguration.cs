using Batazo.Domain.Competitions;
using Batazo.Domain.Pools;
using Batazo.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Batazo.Infrastructure.Persistence.Configurations;

public sealed class PoolConfiguration : IEntityTypeConfiguration<Pool>
{
    public void Configure(EntityTypeBuilder<Pool> builder)
    {
        builder.ToTable("pools", t =>
        {
            t.HasCheckConstraint(
                "ck_pools_scoring_rules",
                "outcome_points >= 0 AND difference_points >= outcome_points AND exact_points >= difference_points");
        });

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Name)
            .HasMaxLength(Pool.NameMaxLength)
            .IsRequired();

        builder.Property(p => p.InviteCode)
            .HasMaxLength(InviteCodeGenerator.Length)
            .IsRequired();

        builder.Property(p => p.CreatedAt)
            .IsRequired();

        builder.Property(p => p.FinalizedAt)
            .HasColumnType("timestamp with time zone");

        builder.Ignore(p => p.IsFinalized);

        builder.OwnsOne(p => p.ScoringRules, sr =>
        {
            sr.Property(r => r.ExactPoints).HasColumnName("exact_points").IsRequired();
            sr.Property(r => r.DifferencePoints).HasColumnName("difference_points").IsRequired();
            sr.Property(r => r.OutcomePoints).HasColumnName("outcome_points").IsRequired();
        });

        builder.HasIndex(p => p.InviteCode)
            .IsUnique();

        builder.HasIndex(p => p.CompetitionId);
        builder.HasIndex(p => p.AdminUserId);

        builder.HasOne<Competition>()
            .WithMany()
            .HasForeignKey(p => p.CompetitionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(p => p.AdminUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
