using System.Net;
using System.Net.Http.Json;
using Batazo.Api.Contracts.Admin.Matches;
using Batazo.Api.Contracts.Pools;
using Batazo.Api.Contracts.Predictions;
using Batazo.Api.Tests.Infrastructure;
using Batazo.Domain.Competitions;
using Batazo.Infrastructure.Identity;
using Batazo.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Batazo.Api.Tests.Pools;

public sealed class PoolStandingsEndpointsTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    private async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = CreateClient();
        var user = await AuthTestHelpers.RegisterAndSignInAsync(client, "standings_admin@example.com", "standings_admin");
        await Factory.AssignRoleAsync(user.Id, Roles.Admin);
        await AuthTestHelpers.LogoutAsync(client);
        Assert.Equal(HttpStatusCode.NoContent, (await AuthTestHelpers.LoginAsync(client, "standings_admin@example.com")).StatusCode);
        return client;
    }

    [Fact]
    public async Task Standings_rank_members_with_tiebreakers_shared_positions_matchday_filter_and_404_for_outsiders()
    {
        using var adminClient = await CreateAdminClientAsync();
        using var anaClient = CreateClient();
        using var betoClient = CreateClient();
        using var carlaClient = CreateClient();
        using var diegoClient = CreateClient();
        using var outsiderClient = CreateClient();

        await AuthTestHelpers.RegisterAndSignInAsync(anaClient, "st_ana@example.com", "st_ana");
        await AuthTestHelpers.RegisterAndSignInAsync(betoClient, "st_beto@example.com", "st_beto");
        await AuthTestHelpers.RegisterAndSignInAsync(carlaClient, "st_carla@example.com", "st_carla");
        await AuthTestHelpers.RegisterAndSignInAsync(diegoClient, "st_diego@example.com", "st_diego");
        await AuthTestHelpers.RegisterAndSignInAsync(outsiderClient, "st_outsider@example.com", "st_outsider");

        var (competitionId, md1Id, md2Id, match1Id, match1Version, match2Id, match2Version) =
            await SeedTwoMatchdaysAsync();

        var pool = (await (await anaClient.PostAsJsonAsync("/api/pools", new CreatePoolRequest
        {
            Name = "Quiniela Tabla",
            CompetitionId = competitionId,
        })).Content.ReadFromJsonAsync<PoolDetailResponse>())!;

        foreach (var memberClient in new[] { betoClient, carlaClient, diegoClient })
        {
            Assert.Equal(HttpStatusCode.OK, (await memberClient.PostAsJsonAsync("/api/pools/join", new JoinPoolRequest
            {
                InviteCode = pool.InviteCode!,
            })).StatusCode);
        }

        // Outsider gets 404
        Assert.Equal(HttpStatusCode.NotFound, (await outsiderClient.GetAsync($"/api/pools/{pool.Id}/standings")).StatusCode);

        // Predictions for match1 (final result will be 2-1) and match2 (final result will be 1-1)
        // ana: 2-1 (Exact: 5) + 0-0 (Diff: 3) => 8 pts, 1 exact, 1 diff, 2 pred
        // beto: 2-1 (Exact: 5) + 2-2 (Diff: 3) => 8 pts, 1 exact, 1 diff, 2 pred (tied with ana -> pos 1, 1)
        // carla: 1-0 (Diff: 3) + 1-1 (Exact: 5) => 8 pts, 1 exact, 1 diff -> let's make carla 1-0 (Diff 3) + 2-1 (Miss 0) => 3 pts (pos 3)
        // diego: no predictions => 0 pts, 0 pred (pos 4)
        Assert.Equal(HttpStatusCode.OK, (await anaClient.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", new SavePredictionsBatchRequest
        {
            Items =
            [
                new PredictionInputItem { MatchId = match1Id, HomeGoals = 2, AwayGoals = 1 },
                new PredictionInputItem { MatchId = match2Id, HomeGoals = 0, AwayGoals = 0 },
            ],
        })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await betoClient.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", new SavePredictionsBatchRequest
        {
            Items =
            [
                new PredictionInputItem { MatchId = match1Id, HomeGoals = 2, AwayGoals = 1 },
                new PredictionInputItem { MatchId = match2Id, HomeGoals = 2, AwayGoals = 2 },
            ],
        })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await carlaClient.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", new SavePredictionsBatchRequest
        {
            Items =
            [
                new PredictionInputItem { MatchId = match1Id, HomeGoals = 1, AwayGoals = 0 },
                new PredictionInputItem { MatchId = match2Id, HomeGoals = 2, AwayGoals = 1 },
            ],
        })).StatusCode);

        // Enter official results
        Assert.Equal(HttpStatusCode.OK, (await adminClient.PostAsJsonAsync($"/api/admin/matches/{match1Id}/result", new SetMatchResultRequest
        {
            HomeScore = 2,
            AwayScore = 1,
            Version = match1Version,
        })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await adminClient.PostAsJsonAsync($"/api/admin/matches/{match2Id}/result", new SetMatchResultRequest
        {
            HomeScore = 1,
            AwayScore = 1,
            Version = match2Version,
        })).StatusCode);

        // General standings viewed by beto
        var overall = (await betoClient.GetFromJsonAsync<PoolStandingsResponse>($"/api/pools/{pool.Id}/standings"))!;
        Assert.Null(overall.MatchdayId);
        Assert.Equal(4, overall.Rows.Count);
        Assert.Equal(["st_ana", "st_beto", "st_carla", "st_diego"], overall.Rows.Select(r => r.Username));
        Assert.Equal([1, 1, 3, 4], overall.Rows.Select(r => r.Position));
        Assert.Equal([8, 8, 3, 0], overall.Rows.Select(r => r.Points));
        Assert.Equal([1, 1, 0, 0], overall.Rows.Select(r => r.ExactCount));
        Assert.Equal([1, 1, 1, 0], overall.Rows.Select(r => r.DifferenceCount));
        Assert.Equal([2, 2, 2, 0], overall.Rows.Select(r => r.PredictedCount));
        Assert.True(overall.Rows[1].IsCurrentUser);
        Assert.False(overall.Rows[0].IsCurrentUser);

        // Matchday 2 standings only: ana=3 (0 exact, 1 diff), beto=3 (0 exact, 1 diff), carla=0, diego=0
        var md2Standings = (await anaClient.GetFromJsonAsync<PoolStandingsResponse>($"/api/pools/{pool.Id}/standings?matchdayId={md2Id}"))!;
        Assert.Equal(md2Id, md2Standings.MatchdayId);
        Assert.Equal([1, 1, 3, 3], md2Standings.Rows.Select(r => r.Position));
        Assert.Equal([3, 3, 0, 0], md2Standings.Rows.Select(r => r.Points));
        Assert.Equal([1, 1, 1, 0], md2Standings.Rows.Select(r => r.PredictedCount));
        Assert.True(md2Standings.Rows[0].IsCurrentUser);

        // Matchday 1 standings only: ana=5, beto=5, carla=3, diego=0
        var md1Standings = (await anaClient.GetFromJsonAsync<PoolStandingsResponse>($"/api/pools/{pool.Id}/standings?matchdayId={md1Id}"))!;
        Assert.Equal(md1Id, md1Standings.MatchdayId);
        Assert.Equal([1, 1, 3, 4], md1Standings.Rows.Select(r => r.Position));
        Assert.Equal([5, 5, 3, 0], md1Standings.Rows.Select(r => r.Points));
    }

    private async Task<(Guid CompetitionId, Guid Md1Id, Guid Md2Id, Guid Match1Id, uint Match1Version, Guid Match2Id, uint Match2Version)> SeedTwoMatchdaysAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
        var now = Factory.TimeProvider.GetUtcNow();

        var t1 = Team.Create("Equipo Uno", "EQ1", "#0C2256", now).Value;
        var t2 = Team.Create("Equipo Dos", "EQ2", "#B42318", now).Value;
        db.Teams.AddRange(t1, t2);

        var comp = Competition.Create("Copa Tabla", "2026", CompetitionSource.Manual, now).Value;
        comp.AddTeam(t1);
        comp.AddTeam(t2);
        var md1 = comp.AddNumberedMatchday();
        var md2 = comp.AddNumberedMatchday();
        var m1 = Match.Create(comp.Id, md1.Id, t1.Id, t2.Id, now.AddHours(2)).Value;
        var m2 = Match.Create(comp.Id, md2.Id, t2.Id, t1.Id, now.AddHours(4)).Value;

        db.Competitions.Add(comp);
        db.Matchdays.AddRange(md1, md2);
        db.Matches.AddRange(m1, m2);
        await db.SaveChangesAsync();

        var v1 = await db.Matches.AsNoTracking().Where(m => m.Id == m1.Id).Select(m => m.Version).SingleAsync();
        var v2 = await db.Matches.AsNoTracking().Where(m => m.Id == m2.Id).Select(m => m.Version).SingleAsync();
        return (comp.Id, md1.Id, md2.Id, m1.Id, v1, m2.Id, v2);
    }
}
