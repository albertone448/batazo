using System.Net;
using System.Net.Http.Json;
using Batazo.Api.Contracts.Admin.Matches;
using Batazo.Api.Contracts.Pools;
using Batazo.Api.Contracts.Predictions;
using Batazo.Api.Tests.Infrastructure;
using Batazo.Domain.Competitions;
using Batazo.Domain.Predictions;
using Batazo.Infrastructure.Identity;
using Batazo.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Batazo.Api.Tests.Admin;

public sealed class AdminMatchResultsEndpointsTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    private async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = CreateClient();
        var user = await AuthTestHelpers.RegisterAndSignInAsync(client, "res_admin@example.com", "res_admin");
        await Factory.AssignRoleAsync(user.Id, Roles.Admin);
        await AuthTestHelpers.LogoutAsync(client);
        Assert.Equal(HttpStatusCode.NoContent, (await AuthTestHelpers.LoginAsync(client, "res_admin@example.com")).StatusCode);
        return client;
    }

    [Fact]
    public async Task Admin_enters_and_corrects_result_with_audit_scoring_and_concurrency_check()
    {
        using var adminClient = await CreateAdminClientAsync();
        using var playerClient = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(playerClient, "res_player@example.com", "res_player");

        var (competitionId, matchId, initialVersion) = await SeedCompetitionAndMatchAsync();

        // Player creates pool and predicts 2-1
        var pool = (await (await playerClient.PostAsJsonAsync("/api/pools", new CreatePoolRequest
        {
            Name = "Quiniela Resultados",
            CompetitionId = competitionId,
        })).Content.ReadFromJsonAsync<PoolDetailResponse>())!;

        Assert.Equal(HttpStatusCode.OK, (await playerClient.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", new SavePredictionsBatchRequest
        {
            Items = [new PredictionInputItem { MatchId = matchId, HomeGoals = 2, AwayGoals = 1 }],
        })).StatusCode);

        // Regular player gets 403 on result endpoint
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await playerClient.PostAsJsonAsync($"/api/admin/matches/{matchId}/result", new SetMatchResultRequest
            {
                HomeScore = 2,
                AwayScore = 1,
                Version = initialVersion,
            })).StatusCode);

        // Admin enters official result 2-1 -> Finished, 5 points awarded, audit logged
        var res1 = await adminClient.PostAsJsonAsync($"/api/admin/matches/{matchId}/result", new SetMatchResultRequest
        {
            HomeScore = 2,
            AwayScore = 1,
            Version = initialVersion,
        });
        Assert.Equal(HttpStatusCode.OK, res1.StatusCode);
        var finished = (await res1.Content.ReadFromJsonAsync<AdminMatchResponse>())!;
        Assert.Equal("Finished", finished.Status);
        Assert.Equal(2, finished.HomeScore);
        Assert.Equal(1, finished.AwayScore);
        Assert.NotEqual(initialVersion, finished.Version);

        // Stale version fails with 409 match.concurrency-conflict
        var staleRes = await adminClient.PostAsJsonAsync($"/api/admin/matches/{matchId}/result", new SetMatchResultRequest
        {
            HomeScore = 0,
            AwayScore = 0,
            Version = initialVersion,
        });
        Assert.Equal(HttpStatusCode.Conflict, staleRes.StatusCode);
        Assert.Contains("match.concurrency-conflict", await staleRes.Content.ReadAsStringAsync());

        // Verify 5 points in DB
        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
            var pred = await db.Predictions.SingleAsync(p => p.MatchId == matchId && p.PoolId == pool.Id);
            Assert.Equal(5, pred.Points);
            Assert.Equal(PredictionHitType.Exact, pred.HitType);
        }

        // Admin corrects score to 1-1 -> points recalculated to 0 (Miss), 2 audit entries total
        var res2 = await adminClient.PostAsJsonAsync($"/api/admin/matches/{matchId}/result", new SetMatchResultRequest
        {
            HomeScore = 1,
            AwayScore = 1,
            Version = finished.Version,
        });
        Assert.Equal(HttpStatusCode.OK, res2.StatusCode);

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
            var pred = await db.Predictions.SingleAsync(p => p.MatchId == matchId && p.PoolId == pool.Id);
            Assert.Equal(0, pred.Points);
            Assert.Equal(PredictionHitType.Miss, pred.HitType);

            var audits = await db.MatchAuditLogs.Where(a => a.MatchId == matchId).ToListAsync();
            Assert.Equal(2, audits.Count);
        }
    }

    [Fact]
    public async Task Admin_can_suspend_reschedule_resume_cancel_and_inspect_audit_log()
    {
        using var adminClient = await CreateAdminClientAsync();
        var (_, matchId, version) = await SeedCompetitionAndMatchAsync();

        // Suspend
        var suspRes = await adminClient.PostAsJsonAsync($"/api/admin/matches/{matchId}/status", new ChangeMatchStatusRequest
        {
            Action = "Suspend",
            Version = version,
        });
        Assert.Equal(HttpStatusCode.OK, suspRes.StatusCode);
        var suspended = (await suspRes.Content.ReadFromJsonAsync<AdminMatchResponse>())!;
        Assert.Equal("Suspended", suspended.Status);

        // Reschedule to +48h
        var newKickoff = Factory.TimeProvider.GetUtcNow().AddHours(48);
        var reschedRes = await adminClient.PostAsJsonAsync($"/api/admin/matches/{matchId}/status", new ChangeMatchStatusRequest
        {
            Action = "Reschedule",
            NewKickoffAt = newKickoff,
            Version = suspended.Version,
        });
        Assert.Equal(HttpStatusCode.OK, reschedRes.StatusCode);
        var rescheduled = (await reschedRes.Content.ReadFromJsonAsync<AdminMatchResponse>())!;

        // Resume (Start) -> InPlay + HasStarted
        var startRes = await adminClient.PostAsJsonAsync($"/api/admin/matches/{matchId}/status", new ChangeMatchStatusRequest
        {
            Action = "Start",
            Version = rescheduled.Version,
        });
        Assert.Equal(HttpStatusCode.OK, startRes.StatusCode);
        var inPlay = (await startRes.Content.ReadFromJsonAsync<AdminMatchResponse>())!;
        Assert.Equal("InPlay", inPlay.Status);
        Assert.True(inPlay.HasStarted);

        // Cancel -> final state
        var cancelRes = await adminClient.PostAsJsonAsync($"/api/admin/matches/{matchId}/status", new ChangeMatchStatusRequest
        {
            Action = "Cancel",
            Version = inPlay.Version,
        });
        Assert.Equal(HttpStatusCode.OK, cancelRes.StatusCode);
        var cancelled = (await cancelRes.Content.ReadFromJsonAsync<AdminMatchResponse>())!;
        Assert.Equal("Cancelled", cancelled.Status);

        // Further transitions rejected with 409
        var invalidRes = await adminClient.PostAsJsonAsync($"/api/admin/matches/{matchId}/status", new ChangeMatchStatusRequest
        {
            Action = "Start",
            Version = cancelled.Version,
        });
        Assert.Equal(HttpStatusCode.Conflict, invalidRes.StatusCode);

        // Audit log contains all 4 changes
        var auditEntries = (await adminClient.GetFromJsonAsync<List<AdminMatchAuditEntryResponse>>($"/api/admin/matches/{matchId}/audit"))!;
        Assert.Equal(4, auditEntries.Count);
        Assert.Equal("Cancelled", auditEntries[0].NewStatus);
        Assert.All(auditEntries, e => Assert.Equal("res_admin", e.PerformedByUsername));
    }

    private async Task<(Guid CompetitionId, Guid MatchId, uint Version)> SeedCompetitionAndMatchAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
        var now = Factory.TimeProvider.GetUtcNow();

        var t1 = Team.Create("Alajuelense", "LDA", "#C8102E", now).Value;
        var t2 = Team.Create("Saprissa", "SAP", "#5A1846", now).Value;
        db.Teams.AddRange(t1, t2);

        var comp = Competition.Create("Liga Resultados", "2026", CompetitionSource.Manual, now).Value;
        comp.AddTeam(t1);
        comp.AddTeam(t2);
        var md = comp.AddNumberedMatchday();
        var match = Match.Create(comp.Id, md.Id, t1.Id, t2.Id, now.AddHours(2)).Value;

        db.Competitions.Add(comp);
        db.Matchdays.Add(md);
        db.Matches.Add(match);
        await db.SaveChangesAsync();

        return (comp.Id, match.Id, match.Version);
    }
}
