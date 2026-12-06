using Batazo.Api.Tests.Infrastructure;
using Batazo.Domain.Competitions;
using Batazo.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Batazo.Api.Tests.Persistence;

public sealed class CompetitionsPersistenceTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Match_optimistic_concurrency_throws_on_stale_update()
    {
        var now = Factory.TimeProvider.GetUtcNow();
        Guid matchId;

        using (var setupScope = Factory.Services.CreateScope())
        {
            var db = setupScope.ServiceProvider.GetRequiredService<BatazoDbContext>();
            var home = Team.Create("Saprissa", "SAP", "#7B1E3A", now).Value;
            var away = Team.Create("Alajuelense", "LDA", "#D61F26", now).Value;
            var competition = Competition.Create("Primera División", "Apertura 2026", CompetitionSource.Manual, now).Value;
            competition.AddTeam(home);
            competition.AddTeam(away);
            var matchday = competition.AddNumberedMatchday();
            var match = Match.Create(competition.Id, matchday.Id, home.Id, away.Id, now.AddDays(2)).Value;
            matchId = match.Id;

            db.Teams.AddRange(home, away);
            db.Competitions.Add(competition);
            db.Matches.Add(match);
            await db.SaveChangesAsync();
        }

        using var scopeA = Factory.Services.CreateScope();
        using var scopeB = Factory.Services.CreateScope();
        var dbA = scopeA.ServiceProvider.GetRequiredService<BatazoDbContext>();
        var dbB = scopeB.ServiceProvider.GetRequiredService<BatazoDbContext>();

        var matchA = await dbA.Matches.SingleAsync(m => m.Id == matchId);
        var matchB = await dbB.Matches.SingleAsync(m => m.Id == matchId);

        Assert.True(matchA.Reschedule(now.AddDays(3)).IsSuccess);
        await dbA.SaveChangesAsync();

        Assert.True(matchB.Reschedule(now.AddDays(4)).IsSuccess);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => dbB.SaveChangesAsync());
    }

    [Fact]
    public async Task Partial_unique_external_index_allows_multiple_nulls_and_blocks_duplicates()
    {
        var now = Factory.TimeProvider.GetUtcNow();

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();

        var manual1 = Team.Create("Herediano", "HER", "#F5C400", now).Value;
        var manual2 = Team.Create("Cartaginés", "CSC", "#0047AB", now).Value;
        var external1 = Team.Create("Real Madrid", "RMA", "#FFFFFF", now, "football-data", "86").Value;

        db.Teams.AddRange(manual1, manual2, external1);
        await db.SaveChangesAsync();

        var externalDuplicate = Team.Create("Real Madrid Dup", "RMD", "#FFFFFF", now, "football-data", "86").Value;
        db.Teams.Add(externalDuplicate);
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
