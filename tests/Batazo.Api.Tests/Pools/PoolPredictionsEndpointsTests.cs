using System.Net;
using System.Net.Http.Json;
using Batazo.Api.Contracts.Pools;
using Batazo.Api.Contracts.Predictions;
using Batazo.Api.Tests.Infrastructure;
using Batazo.Domain.Competitions;
using Batazo.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Batazo.Api.Tests.Pools;

public sealed class PoolPredictionsEndpointsTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Member_can_create_edit_and_handle_closed_matches_and_outsider_gets_404()
    {
        var (competitionId, match1Id, match2Id, otherCompMatchId) = await SeedMatchesAsync();

        using var ownerClient = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(ownerClient, "pred_owner@example.com", "pred_owner");

        var pool = (await (await ownerClient.PostAsJsonAsync("/api/pools", new CreatePoolRequest
        {
            Name = "Quiniela Pronósticos",
            CompetitionId = competitionId,
        })).Content.ReadFromJsonAsync<PoolDetailResponse>())!;

        using var outsiderClient = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(outsiderClient, "pred_outsider@example.com", "pred_outsider");
        Assert.Equal(HttpStatusCode.NotFound, (await outsiderClient.GetAsync($"/api/pools/{pool.Id}/matches")).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await outsiderClient.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", new SavePredictionsBatchRequest
            {
                Items = [new PredictionInputItem { MatchId = match1Id, HomeGoals = 1, AwayGoals = 0 }],
            })).StatusCode);

        // Match outside pool competition -> 404
        var wrongCompRes = await ownerClient.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", new SavePredictionsBatchRequest
        {
            Items = [new PredictionInputItem { MatchId = otherCompMatchId, HomeGoals = 1, AwayGoals = 1 }],
        });
        Assert.Equal(HttpStatusCode.NotFound, wrongCompRes.StatusCode);
        Assert.Contains("prediction.match-not-in-competition", await wrongCompRes.Content.ReadAsStringAsync());

        // Create prediction for match1
        var save1Res = await ownerClient.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", new SavePredictionsBatchRequest
        {
            Items = [new PredictionInputItem { MatchId = match1Id, HomeGoals = 2, AwayGoals = 1 }],
        });
        Assert.Equal(HttpStatusCode.OK, save1Res.StatusCode);
        var saved1 = (await save1Res.Content.ReadFromJsonAsync<SavePredictionsBatchResponse>())!;
        Assert.Single(saved1.Saved);
        Assert.Empty(saved1.ClosedMatchIds);

        // Advance 5 minutes and edit prediction -> UpdatedAt changes
        Factory.TimeProvider.Advance(TimeSpan.FromMinutes(5));
        var editRes = await ownerClient.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", new SavePredictionsBatchRequest
        {
            Items = [new PredictionInputItem { MatchId = match1Id, HomeGoals = 3, AwayGoals = 0 }],
        });
        Assert.Equal(HttpStatusCode.OK, editRes.StatusCode);

        var matchesView = (await ownerClient.GetFromJsonAsync<PoolMatchesResponse>($"/api/pools/{pool.Id}/matches"))!;
        var m1 = Assert.Single(matchesView.Matches, m => m.Id == match1Id);
        Assert.NotNull(m1.MyPrediction);
        Assert.Equal(3, m1.MyPrediction.HomeGoals);
        Assert.Equal(0, m1.MyPrediction.AwayGoals);
        Assert.True(m1.MyPrediction.UpdatedAt > m1.MyPrediction.CreatedAt);

        // Advance clock past match1 kickoff (2h) while match2 (6h) is still open
        Factory.TimeProvider.Advance(TimeSpan.FromHours(2));

        // Submitting only closed match1 -> 409 prediction.closed
        var onlyClosedRes = await ownerClient.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", new SavePredictionsBatchRequest
        {
            Items = [new PredictionInputItem { MatchId = match1Id, HomeGoals = 0, AwayGoals = 0 }],
        });
        Assert.Equal(HttpStatusCode.Conflict, onlyClosedRes.StatusCode);
        Assert.Contains("prediction.closed", await onlyClosedRes.Content.ReadAsStringAsync());

        // Submitting mixed batch (closed match1 + open match2) -> 200, match2 saved, match1 in closedMatchIds
        var mixedRes = await ownerClient.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", new SavePredictionsBatchRequest
        {
            Items =
            [
                new PredictionInputItem { MatchId = match1Id, HomeGoals = 0, AwayGoals = 0 },
                new PredictionInputItem { MatchId = match2Id, HomeGoals = 1, AwayGoals = 1 },
            ],
        });
        Assert.Equal(HttpStatusCode.OK, mixedRes.StatusCode);
        var mixed = (await mixedRes.Content.ReadFromJsonAsync<SavePredictionsBatchResponse>())!;
        Assert.Single(mixed.Saved, s => s.MatchId == match2Id);
        Assert.Single(mixed.ClosedMatchIds, id => id == match1Id);
    }

    [Fact]
    public async Task Simultaneous_prediction_submits_never_return_500_or_create_duplicates()
    {
        var (competitionId, match1Id, _, _) = await SeedMatchesAsync();

        using var client = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(client, "pred_race@example.com", "pred_race");

        var pool = (await (await client.PostAsJsonAsync("/api/pools", new CreatePoolRequest
        {
            Name = "Quiniela Race",
            CompetitionId = competitionId,
        })).Content.ReadFromJsonAsync<PoolDetailResponse>())!;

        var payload = new SavePredictionsBatchRequest
        {
            Items = [new PredictionInputItem { MatchId = match1Id, HomeGoals = 2, AwayGoals = 2 }],
        };

        var tasks = Enumerable.Range(0, 2)
            .Select(_ => client.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", payload))
            .ToArray();

        var responses = await Task.WhenAll(tasks);
        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
        var count = await db.Predictions.CountAsync(p => p.PoolId == pool.Id && p.MatchId == match1Id);
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task Others_predictions_are_blocked_until_finished_and_visible_only_to_members()
    {
        var (competitionId, match1Id, _, _) = await SeedMatchesAsync();

        using var ownerClient = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(ownerClient, "vis_owner@example.com", "vis_owner");

        var pool = (await (await ownerClient.PostAsJsonAsync("/api/pools", new CreatePoolRequest
        {
            Name = "Quiniela Visibilidad",
            CompetitionId = competitionId,
        })).Content.ReadFromJsonAsync<PoolDetailResponse>())!;

        using var memberClient = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(memberClient, "vis_member@example.com", "vis_member");
        Assert.Equal(HttpStatusCode.OK, (await memberClient.PostAsJsonAsync("/api/pools/join", new JoinPoolRequest { InviteCode = pool.InviteCode! })).StatusCode);

        using var outsiderClient = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(outsiderClient, "vis_outsider@example.com", "vis_outsider");

        Assert.Equal(HttpStatusCode.OK, (await ownerClient.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", new SavePredictionsBatchRequest
        {
            Items = [new PredictionInputItem { MatchId = match1Id, HomeGoals = 2, AwayGoals = 1 }],
        })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await memberClient.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", new SavePredictionsBatchRequest
        {
            Items = [new PredictionInputItem { MatchId = match1Id, HomeGoals = 0, AwayGoals = 1 }],
        })).StatusCode);

        // Scheduled -> 409 prediction.not-visible-yet
        var scheduledRes = await memberClient.GetAsync($"/api/pools/{pool.Id}/matches/{match1Id}/predictions");
        Assert.Equal(HttpStatusCode.Conflict, scheduledRes.StatusCode);
        Assert.Contains("prediction.not-visible-yet", await scheduledRes.Content.ReadAsStringAsync());

        // InPlay -> still 409
        await UpdateMatchStateAsync(match1Id, m => m.Start());
        Assert.Equal(HttpStatusCode.Conflict, (await memberClient.GetAsync($"/api/pools/{pool.Id}/matches/{match1Id}/predictions")).StatusCode);

        // Suspended -> still 409
        await UpdateMatchStateAsync(match1Id, m => m.Suspend());
        Assert.Equal(HttpStatusCode.Conflict, (await memberClient.GetAsync($"/api/pools/{pool.Id}/matches/{match1Id}/predictions")).StatusCode);

        // Finished -> member sees both predictions, outsider gets 404
        await UpdateMatchStateAsync(match1Id, m => m.Finish(2, 1));

        var finishedRes = await memberClient.GetAsync($"/api/pools/{pool.Id}/matches/{match1Id}/predictions");
        Assert.Equal(HttpStatusCode.OK, finishedRes.StatusCode);
        var items = (await finishedRes.Content.ReadFromJsonAsync<List<PoolMatchPredictionItemResponse>>())!;
        Assert.Equal(2, items.Count);
        Assert.Contains(items, i => i.Username == "vis_owner" && i.HomeGoals == 2 && i.AwayGoals == 1 && !i.IsCurrentUser);
        Assert.Contains(items, i => i.Username == "vis_member" && i.HomeGoals == 0 && i.AwayGoals == 1 && i.IsCurrentUser);

        Assert.Equal(HttpStatusCode.NotFound, (await outsiderClient.GetAsync($"/api/pools/{pool.Id}/matches/{match1Id}/predictions")).StatusCode);
    }

    private async Task UpdateMatchStateAsync(Guid matchId, Action<Match> mutate)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
        var match = await db.Matches.SingleAsync(m => m.Id == matchId);
        mutate(match);
        await db.SaveChangesAsync();
    }

    private async Task<(Guid CompetitionId, Guid Match1Id, Guid Match2Id, Guid OtherCompMatchId)> SeedMatchesAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
        var now = Factory.TimeProvider.GetUtcNow();

        var t1 = Team.Create("Alajuelense", "LDA", "#C8102E", now).Value;
        var t2 = Team.Create("Saprissa", "SAP", "#5A1846", now).Value;
        db.Teams.AddRange(t1, t2);

        var comp1 = Competition.Create("Liga Pred", "2026", CompetitionSource.Manual, now).Value;
        comp1.AddTeam(t1);
        comp1.AddTeam(t2);
        var md1 = comp1.AddNumberedMatchday();

        var comp2 = Competition.Create("Otra Liga", "2026", CompetitionSource.Manual, now).Value;
        comp2.AddTeam(t1);
        comp2.AddTeam(t2);
        var md2 = comp2.AddNumberedMatchday();

        var m1 = Match.Create(comp1.Id, md1.Id, t1.Id, t2.Id, now.AddHours(2)).Value;
        var m2 = Match.Create(comp1.Id, md1.Id, t2.Id, t1.Id, now.AddHours(6)).Value;
        var other = Match.Create(comp2.Id, md2.Id, t1.Id, t2.Id, now.AddHours(4)).Value;

        db.Competitions.AddRange(comp1, comp2);
        db.Matchdays.AddRange(md1, md2);
        db.Matches.AddRange(m1, m2, other);
        await db.SaveChangesAsync();

        return (comp1.Id, m1.Id, m2.Id, other.Id);
    }
}
