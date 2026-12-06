using Batazo.Domain.Pools;
using Batazo.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Batazo.Infrastructure.Persistence.Configurations;

public sealed class PoolMembershipAuditConfiguration : IEntityTypeConfiguration<PoolMembershipAudit>
{
    public void Configure(EntityTypeBuilder<PoolMembershipAudit> builder)
    {
        builder.ToTable("pool_membership_audits");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Action)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(a => a.OccurredAt)
            .IsRequired();

        builder.HasIndex(a => new { a.PoolId, a.OccurredAt });

        builder.HasOne<Pool>()
            .WithMany()
            .HasForeignKey(a => a.PoolId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(a => a.PerformedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
