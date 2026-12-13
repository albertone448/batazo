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

public sealed class PoolFinalizationEndpointsTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    private async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = CreateClient();
        var user = await AuthTestHelpers.RegisterAndSignInAsync(client, "fin_admin@example.com", "fin_admin");
        await Factory.AssignRoleAsync(user.Id, Roles.Admin);
        await AuthTestHelpers.LogoutAsync(client);
        Assert.Equal(HttpStatusCode.NoContent, (await AuthTestHelpers.LoginAsync(client, "fin_admin@example.com")).StatusCode);
        return client;
    }

    [Fact]
    public async Task Finalized_pool_freezes_standings_rejects_predictions_and_joins_and_can_be_reopened()
    {
        using var adminClient = await CreateAdminClientAsync();
        using var ownerClient = CreateClient();
        using var lateClient = CreateClient();

        await AuthTestHelpers.RegisterAndSignInAsync(ownerClient, "fin_owner@example.com", "fin_owner");
        await AuthTestHelpers.RegisterAndSignInAsync(lateClient, "fin_late@example.com", "fin_late");

        var (competitionId, match1Id, v1, match2Id) = await SeedMatchesAsync();

        var pool = (await (await ownerClient.PostAsJsonAsync("/api/pools", new CreatePoolRequest
        {
            Name = "Quiniela Finalizable",
            CompetitionId = competitionId,
        })).Content.ReadFromJsonAsync<PoolDetailResponse>())!;

        Assert.Equal(HttpStatusCode.OK, (await ownerClient.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", new SavePredictionsBatchRequest
        {
            Items = [new PredictionInputItem { MatchId = match1Id, HomeGoals = 2, AwayGoals = 1 }],
        })).StatusCode);

        // Score match1 as 2-1 -> owner has 5 pts
        var score1 = (await (await adminClient.PostAsJsonAsync($"/api/admin/matches/{match1Id}/result", new SetMatchResultRequest
        {
            HomeScore = 2,
            AwayScore = 1,
            Version = v1,
        })).Content.ReadFromJsonAsync<AdminMatchResponse>())!;

        // Finalize pool
        Assert.Equal(HttpStatusCode.OK, (await ownerClient.PostAsync($"/api/pools/{pool.Id}/finalize", null)).StatusCode);

        var detail = (await ownerClient.GetFromJsonAsync<PoolDetailResponse>($"/api/pools/{pool.Id}"))!;
        Assert.True(detail.IsFinalized);
        Assert.Null(detail.InviteCode);
        Assert.Equal(["fin_owner"], detail.Winners);

        // Rejects new predictions (409) and new joins (409)
        var predRes = await ownerClient.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", new SavePredictionsBatchRequest
        {
            Items = [new PredictionInputItem { MatchId = match2Id, HomeGoals = 1, AwayGoals = 0 }],
        });
        Assert.Equal(HttpStatusCode.Conflict, predRes.StatusCode);
        Assert.Contains("pool.finalized", await predRes.Content.ReadAsStringAsync());

        var joinRes = await lateClient.PostAsJsonAsync("/api/pools/join", new JoinPoolRequest { InviteCode = pool.InviteCode! });
        Assert.Equal(HttpStatusCode.Conflict, joinRes.StatusCode);

        // Later result correction to 0-3 (0 pts) does NOT alter frozen standings (still 5 pts!)
        Assert.Equal(HttpStatusCode.OK, (await adminClient.PostAsJsonAsync($"/api/admin/matches/{match1Id}/result", new SetMatchResultRequest
        {
            HomeScore = 0,
            AwayScore = 3,
            Version = score1.Version,
        })).StatusCode);

        var frozenStandings = (await ownerClient.GetFromJsonAsync<PoolStandingsResponse>($"/api/pools/{pool.Id}/standings"))!;
        Assert.Equal(5, Assert.Single(frozenStandings.Rows).Points);

        // Reopen pool -> snapshot deleted, live standings now show 0 pts, joins & predictions work again!
        Assert.Equal(HttpStatusCode.NoContent, (await ownerClient.PostAsync($"/api/pools/{pool.Id}/reopen", null)).StatusCode);

        var liveStandings = (await ownerClient.GetFromJsonAsync<PoolStandingsResponse>($"/api/pools/{pool.Id}/standings"))!;
        Assert.Equal(0, Assert.Single(liveStandings.Rows).Points);

        Assert.Equal(HttpStatusCode.OK, (await lateClient.PostAsJsonAsync("/api/pools/join", new JoinPoolRequest { InviteCode = pool.InviteCode! })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ownerClient.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", new SavePredictionsBatchRequest
        {
            Items = [new PredictionInputItem { MatchId = match2Id, HomeGoals = 1, AwayGoals = 0 }],
        })).StatusCode);
    }

    private async Task<(Guid CompetitionId, Guid Match1Id, uint V1, Guid Match2Id)> SeedMatchesAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
        var now = Factory.TimeProvider.GetUtcNow();

        var t1 = Team.Create("Fin Uno", "FI1", "#0C2256", now).Value;
        var t2 = Team.Create("Fin Dos", "FI2", "#B42318", now).Value;
        db.Teams.AddRange(t1, t2);

        var comp = Competition.Create("Copa Fin", "2026", CompetitionSource.Manual, now).Value;
        comp.AddTeam(t1);
        comp.AddTeam(t2);
        var md = comp.AddNumberedMatchday();
        var m1 = Match.Create(comp.Id, md.Id, t1.Id, t2.Id, now.AddHours(2)).Value;
        var m2 = Match.Create(comp.Id, md.Id, t2.Id, t1.Id, now.AddHours(4)).Value;

        db.Competitions.Add(comp);
        db.Matchdays.Add(md);
        db.Matches.AddRange(m1, m2);
        await db.SaveChangesAsync();

        var v1 = await db.Matches.AsNoTracking().Where(m => m.Id == m1.Id).Select(m => m.Version).SingleAsync();
        return (comp.Id, m1.Id, v1, m2.Id);
    }
}
