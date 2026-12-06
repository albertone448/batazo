using Batazo.Api.Tests.Infrastructure;
using Batazo.Domain.Competitions;
using Batazo.Domain.Pools;
using Batazo.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Batazo.Api.Tests.Persistence;

public sealed class PoolsPersistenceTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Duplicate_invite_code_raises_postgres_unique_violation()
    {
        using var client = CreateClient();
        var user = await AuthTestHelpers.RegisterAndSignInAsync(client, "pool_persist@example.com", "pool_persist");

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
        var now = Factory.TimeProvider.GetUtcNow();

        var comp = Competition.Create("Liga Persist", "2026", CompetitionSource.Manual, now).Value;
        db.Competitions.Add(comp);
        await db.SaveChangesAsync();

        var pool1 = Pool.Create("Quiniela 1", comp.Id, user.Id, "12345678", ScoringRules.Default, now).Value;
        db.Pools.Add(pool1);
        await db.SaveChangesAsync();

        var pool2 = Pool.Create("Quiniela 2", comp.Id, user.Id, "12345678", ScoringRules.Default, now).Value;
        db.Pools.Add(pool2);

        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.True(PostgresErrorHelper.IsUniqueViolation(ex));
    }

    [Fact]
    public async Task Pool_member_composite_pk_prevents_duplicate_membership()
    {
        using var client = CreateClient();
        var user = await AuthTestHelpers.RegisterAndSignInAsync(client, "pool_member@example.com", "pool_member");

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
        var now = Factory.TimeProvider.GetUtcNow();

        var comp = Competition.Create("Liga Member", "2026", CompetitionSource.Manual, now).Value;
        db.Competitions.Add(comp);
        var pool = Pool.Create("Quiniela Miembros", comp.Id, user.Id, "87654321", ScoringRules.Default, now).Value;
        db.Pools.Add(pool);
        db.PoolMembers.Add(new PoolMember(pool.Id, user.Id, now));
        await db.SaveChangesAsync();

        using var scope2 = Factory.Services.CreateScope();
        var db2 = scope2.ServiceProvider.GetRequiredService<BatazoDbContext>();
        db2.PoolMembers.Add(new PoolMember(pool.Id, user.Id, now.AddSeconds(1)));

        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => db2.SaveChangesAsync());
        Assert.True(PostgresErrorHelper.IsUniqueViolation(ex));
    }
}
