using Batazo.Domain.Pools;
using Batazo.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Batazo.Infrastructure.Persistence.Configurations;

public sealed class PoolMemberConfiguration : IEntityTypeConfiguration<PoolMember>
{
    public void Configure(EntityTypeBuilder<PoolMember> builder)
    {
        builder.ToTable("pool_members");

        builder.HasKey(pm => new { pm.PoolId, pm.UserId });

        builder.Property(pm => pm.JoinedAt)
            .IsRequired();

        builder.HasIndex(pm => pm.UserId);

        builder.HasOne<Pool>()
            .WithMany()
            .HasForeignKey(pm => pm.PoolId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(pm => pm.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
