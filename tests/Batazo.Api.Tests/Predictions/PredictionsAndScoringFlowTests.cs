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

namespace Batazo.Api.Tests.Predictions;

public sealed class PredictionsAndScoringFlowTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    private async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = CreateClient();
        var user = await AuthTestHelpers.RegisterAndSignInAsync(client, "flow_admin@example.com", "flow_admin");
        await Factory.AssignRoleAsync(user.Id, Roles.Admin);
        await AuthTestHelpers.LogoutAsync(client);
        Assert.Equal(HttpStatusCode.NoContent, (await AuthTestHelpers.LoginAsync(client, "flow_admin@example.com")).StatusCode);
        return client;
    }

    [Fact]
    public async Task Exact_second_kickoff_lock_visibility_and_idempotent_recalculation_work_end_to_end()
    {
        using var adminClient = await CreateAdminClientAsync();
        using var anaClient = CreateClient();
        using var betoClient = CreateClient();

        await AuthTestHelpers.RegisterAndSignInAsync(anaClient, "flow_ana@example.com", "flow_ana");
        await AuthTestHelpers.RegisterAndSignInAsync(betoClient, "flow_beto@example.com", "flow_beto");

        var (competitionId, matchId, _, version) = await SeedMatchesAsync();

        var pool = (await (await anaClient.PostAsJsonAsync("/api/pools", new CreatePoolRequest
        {
            Name = "Quiniela Cierre Exacto",
            CompetitionId = competitionId,
        })).Content.ReadFromJsonAsync<PoolDetailResponse>())!;

        Assert.Equal(HttpStatusCode.OK, (await betoClient.PostAsJsonAsync("/api/pools/join", new JoinPoolRequest
        {
            InviteCode = pool.InviteCode!,
        })).StatusCode);

        // Kickoff is at now + 10 seconds. Advance 9s -> 1 second BEFORE kickoff: still open.
        Factory.TimeProvider.Advance(TimeSpan.FromSeconds(9));
        Assert.Equal(
            HttpStatusCode.OK,
            (await anaClient.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", new SavePredictionsBatchRequest
            {
                Items = [new PredictionInputItem { MatchId = matchId, HomeGoals = 2, AwayGoals = 1 }],
            })).StatusCode);

        // Others' predictions are NOT visible yet (409).
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await betoClient.GetAsync($"/api/pools/{pool.Id}/matches/{matchId}/predictions")).StatusCode);

        // Advance 1s -> EXACT kickoff instant: closed (409).
        Factory.TimeProvider.Advance(TimeSpan.FromSeconds(1));
        var atKickoff = await betoClient.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", new SavePredictionsBatchRequest
        {
            Items = [new PredictionInputItem { MatchId = matchId, HomeGoals = 0, AwayGoals = 0 }],
        });
        Assert.Equal(HttpStatusCode.Conflict, atKickoff.StatusCode);
        Assert.Contains("prediction.closed", await atKickoff.Content.ReadAsStringAsync());

        // Advance 1s -> 1 second AFTER kickoff: still closed (409).
        Factory.TimeProvider.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await betoClient.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", new SavePredictionsBatchRequest
            {
                Items = [new PredictionInputItem { MatchId = matchId, HomeGoals = 0, AwayGoals = 0 }],
            })).StatusCode);

        // Admin enters 2-1 -> Finished, ana gets 5 pts, others' predictions become visible.
        var res1 = await adminClient.PostAsJsonAsync($"/api/admin/matches/{matchId}/result", new SetMatchResultRequest
        {
            HomeScore = 2,
            AwayScore = 1,
            Version = version,
        });
        Assert.Equal(HttpStatusCode.OK, res1.StatusCode);
        var updated1 = (await res1.Content.ReadFromJsonAsync<AdminMatchResponse>())!;

        var visibleRes = await betoClient.GetAsync($"/api/pools/{pool.Id}/matches/{matchId}/predictions");
        Assert.Equal(HttpStatusCode.OK, visibleRes.StatusCode);
        var visibleList = (await visibleRes.Content.ReadFromJsonAsync<List<PoolMatchPredictionItemResponse>>())!;
        var anaPred = Assert.Single(visibleList, p => p.Username == "flow_ana");
        Assert.Equal(5, anaPred.Points);

        // Correction to 1-0 (still +1 goal difference) -> recalculated to 3 pts, idempotent on repeat.
        var res2 = await adminClient.PostAsJsonAsync($"/api/admin/matches/{matchId}/result", new SetMatchResultRequest
        {
            HomeScore = 1,
            AwayScore = 0,
            Version = updated1.Version,
        });
        Assert.Equal(HttpStatusCode.OK, res2.StatusCode);
        var updated2 = (await res2.Content.ReadFromJsonAsync<AdminMatchResponse>())!;

        // Repeat same score 1-0 -> still 3 pts (never doubled).
        var res3 = await adminClient.PostAsJsonAsync($"/api/admin/matches/{matchId}/result", new SetMatchResultRequest
        {
            HomeScore = 1,
            AwayScore = 0,
            Version = updated2.Version,
        });
        Assert.Equal(HttpStatusCode.OK, res3.StatusCode);

        var standings = (await anaClient.GetFromJsonAsync<PoolStandingsResponse>($"/api/pools/{pool.Id}/standings"))!;
        Assert.Equal(3, standings.Rows.Single(r => r.Username == "flow_ana").Points);
    }

    [Fact]
    public async Task Cancelled_match_awards_no_points_and_suspended_match_scores_when_finished()
    {
        using var adminClient = await CreateAdminClientAsync();
        using var playerClient = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(playerClient, "flow_status@example.com", "flow_status");

        var (competitionId, cancelledMatchId, suspendedMatchId, v1) = await SeedMatchesAsync();
        uint v2;
        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
            v2 = await db.Matches.AsNoTracking().Where(m => m.Id == suspendedMatchId).Select(m => m.Version).SingleAsync();
        }

        var pool = (await (await playerClient.PostAsJsonAsync("/api/pools", new CreatePoolRequest
        {
            Name = "Quiniela Estados",
            CompetitionId = competitionId,
        })).Content.ReadFromJsonAsync<PoolDetailResponse>())!;

        Assert.Equal(HttpStatusCode.OK, (await playerClient.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", new SavePredictionsBatchRequest
        {
            Items =
            [
                new PredictionInputItem { MatchId = cancelledMatchId, HomeGoals = 2, AwayGoals = 0 },
                new PredictionInputItem { MatchId = suspendedMatchId, HomeGoals = 1, AwayGoals = 1 },
            ],
        })).StatusCode);

        // Cancel match 1 -> 0 points.
        Assert.Equal(HttpStatusCode.OK, (await adminClient.PostAsJsonAsync($"/api/admin/matches/{cancelledMatchId}/status", new ChangeMatchStatusRequest
        {
            Action = "Cancel",
            Version = v1,
        })).StatusCode);

        // Start then suspend match 2 -> still 0 points.
        var started = (await (await adminClient.PostAsJsonAsync($"/api/admin/matches/{suspendedMatchId}/status", new ChangeMatchStatusRequest
        {
            Action = "Start",
            Version = v2,
        })).Content.ReadFromJsonAsync<AdminMatchResponse>())!;

        var suspended = (await (await adminClient.PostAsJsonAsync($"/api/admin/matches/{suspendedMatchId}/status", new ChangeMatchStatusRequest
        {
            Action = "Suspend",
            Version = started.Version,
        })).Content.ReadFromJsonAsync<AdminMatchResponse>())!;

        var midStandings = (await playerClient.GetFromJsonAsync<PoolStandingsResponse>($"/api/pools/{pool.Id}/standings"))!;
        Assert.Equal(0, Assert.Single(midStandings.Rows).Points);

        // Resume and finish match 2 with 1-1 -> original prediction earns 5 points.
        var resumed = (await (await adminClient.PostAsJsonAsync($"/api/admin/matches/{suspendedMatchId}/status", new ChangeMatchStatusRequest
        {
            Action = "Start",
            Version = suspended.Version,
        })).Content.ReadFromJsonAsync<AdminMatchResponse>())!;

        Assert.Equal(HttpStatusCode.OK, (await adminClient.PostAsJsonAsync($"/api/admin/matches/{suspendedMatchId}/result", new SetMatchResultRequest
        {
            HomeScore = 1,
            AwayScore = 1,
            Version = resumed.Version,
        })).StatusCode);

        var finalStandings = (await playerClient.GetFromJsonAsync<PoolStandingsResponse>($"/api/pools/{pool.Id}/standings"))!;
        Assert.Equal(5, Assert.Single(finalStandings.Rows).Points);
    }

    [Fact]
    public async Task Simultaneous_prediction_submits_do_not_duplicate_and_concurrent_match_edit_returns_409()
    {
        using var adminClient = await CreateAdminClientAsync();
        using var playerClient1 = CreateClient();
        var player = await AuthTestHelpers.RegisterAndSignInAsync(playerClient1, "flow_conc@example.com", "flow_conc");

        // Second HTTP client authenticated as the same user to fire truly simultaneous submits.
        using var playerClient2 = CreateClient();
        Assert.Equal(HttpStatusCode.NoContent, (await AuthTestHelpers.LoginAsync(playerClient2, "flow_conc@example.com")).StatusCode);
        await AuthTestHelpers.RefreshCsrfTokenAsync(playerClient2);

        var (competitionId, matchId, _, version) = await SeedMatchesAsync();

        var pool = (await (await playerClient1.PostAsJsonAsync("/api/pools", new CreatePoolRequest
        {
            Name = "Quiniela Concurrencia",
            CompetitionId = competitionId,
        })).Content.ReadFromJsonAsync<PoolDetailResponse>())!;

        var payload = new SavePredictionsBatchRequest
        {
            Items = [new PredictionInputItem { MatchId = matchId, HomeGoals = 3, AwayGoals = 1 }],
        };

        var submitResponses = await Task.WhenAll(
            playerClient1.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", payload),
            playerClient2.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", payload));

        Assert.All(submitResponses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
            var count = await db.Predictions.CountAsync(p => p.PoolId == pool.Id && p.MatchId == matchId && p.UserId == player.Id);
            Assert.Equal(1, count);
        }

        // Concurrent match edit with stale version -> 409 Conflict.
        var edit1 = await adminClient.PostAsJsonAsync($"/api/admin/matches/{matchId}/result", new SetMatchResultRequest
        {
            HomeScore = 3,
            AwayScore = 1,
            Version = version,
        });
        Assert.Equal(HttpStatusCode.OK, edit1.StatusCode);

        var staleEdit = await adminClient.PostAsJsonAsync($"/api/admin/matches/{matchId}/result", new SetMatchResultRequest
        {
            HomeScore = 2,
            AwayScore = 0,
            Version = version,
        });
        Assert.Equal(HttpStatusCode.Conflict, staleEdit.StatusCode);
        Assert.Contains("match.concurrency-conflict", await staleEdit.Content.ReadAsStringAsync());
    }

    private async Task<(Guid CompetitionId, Guid Match1Id, Guid Match2Id, uint Match1Version)> SeedMatchesAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
        var now = Factory.TimeProvider.GetUtcNow();

        var t1 = Team.Create("Flow Uno", "FL1", "#0C2256", now).Value;
        var t2 = Team.Create("Flow Dos", "FL2", "#B42318", now).Value;
        db.Teams.AddRange(t1, t2);

        var comp = Competition.Create("Copa Flow", "2026", CompetitionSource.Manual, now).Value;
        comp.AddTeam(t1);
        comp.AddTeam(t2);
        var md = comp.AddNumberedMatchday();
        var m1 = Match.Create(comp.Id, md.Id, t1.Id, t2.Id, now.AddSeconds(10)).Value;
        var m2 = Match.Create(comp.Id, md.Id, t2.Id, t1.Id, now.AddHours(2)).Value;

        db.Competitions.Add(comp);
        db.Matchdays.Add(md);
        db.Matches.AddRange(m1, m2);
        await db.SaveChangesAsync();

        var v1 = await db.Matches.AsNoTracking().Where(m => m.Id == m1.Id).Select(m => m.Version).SingleAsync();
        return (comp.Id, m1.Id, m2.Id, v1);
    }
}
