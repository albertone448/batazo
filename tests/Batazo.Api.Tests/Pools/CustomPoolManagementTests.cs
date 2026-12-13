using System.Net;
using System.Net.Http.Json;
using Batazo.Api.Contracts.Admin.Matches;
using Batazo.Api.Contracts.Admin.Teams;
using Batazo.Api.Contracts.Pools;
using Batazo.Api.Contracts.Predictions;
using Batazo.Api.Tests.Infrastructure;
using Batazo.Domain.Competitions;
using Batazo.Infrastructure.Identity;
using Batazo.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Batazo.Api.Tests.Pools;

public sealed class CustomPoolManagementTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Free_pool_admin_can_mix_global_and_private_teams_create_matches_and_keep_everything_isolated()
    {
        var globalTeamId = await SeedGlobalTeamAsync();

        using var ownerClient = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(ownerClient, "free_owner@example.com", "free_owner");

        using var memberClient = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(memberClient, "free_member@example.com", "free_member");

        using var adminClient = CreateClient();
        var adminUser = await AuthTestHelpers.RegisterAndSignInAsync(adminClient, "free_gadmin@example.com", "free_gadmin");
        await Factory.AssignRoleAsync(adminUser.Id, Roles.Admin);
        await AuthTestHelpers.LogoutAsync(adminClient);
        Assert.Equal(HttpStatusCode.NoContent, (await AuthTestHelpers.LoginAsync(adminClient, "free_gadmin@example.com")).StatusCode);

        // 1. Regular user creates a custom free pool (no global Admin needed)
        var poolRes = await ownerClient.PostAsJsonAsync("/api/pools", new CreatePoolRequest
        {
            Name = "Quiniela Oficina",
            IsCustom = true,
            CustomCompetitionName = "Torneo Viernes",
        });
        Assert.Equal(HttpStatusCode.Created, poolRes.StatusCode);
        var pool = (await poolRes.Content.ReadFromJsonAsync<PoolDetailResponse>())!;
        Assert.True(pool.IsCustomCompetition);

        // 2. Private competition is NOT exposed in active global competitions
        var activeComps = (await memberClient.GetFromJsonAsync<List<ActiveCompetitionOptionResponse>>("/api/competitions/active"))!;
        Assert.DoesNotContain(activeComps, c => c.Id == pool.CompetitionId);

        // 3. Pool admin attaches an existing global team AND creates a new private team
        Assert.Equal(
            HttpStatusCode.OK,
            (await ownerClient.PostAsJsonAsync($"/api/pools/{pool.Id}/custom/teams/attach", new AttachGlobalTeamRequest
            {
                TeamId = globalTeamId,
            })).StatusCode);

        var privTeamRes = await ownerClient.PostAsJsonAsync($"/api/pools/{pool.Id}/custom/teams/create", new CreatePrivateTeamRequest
        {
            Name = "Los del Cuarto Piso",
            Code = "CP4",
            Color = "#166534",
        });
        Assert.Equal(HttpStatusCode.Created, privTeamRes.StatusCode);
        var privateTeam = (await privTeamRes.Content.ReadFromJsonAsync<CustomPoolTeamOptionResponse>())!;
        Assert.True(privateTeam.IsPrivate);

        // Private team does NOT leak into global admin team catalog
        var globalTeams = (await adminClient.GetFromJsonAsync<List<TeamResponse>>("/api/admin/teams"))!;
        Assert.DoesNotContain(globalTeams, t => t.Id == privateTeam.Id);

        // 4. Pool admin creates matchday and match between global team and private team
        var mdRes = await ownerClient.PostAsJsonAsync($"/api/pools/{pool.Id}/custom/matchdays", new CreateMatchdayRequest
        {
            IsSpecial = false,
        });
        Assert.Equal(HttpStatusCode.Created, mdRes.StatusCode);
        var matchday = (await mdRes.Content.ReadFromJsonAsync<AdminMatchdayResponse>())!;

        var matchRes = await ownerClient.PostAsJsonAsync($"/api/pools/{pool.Id}/custom/matches", new CreateMatchRequest
        {
            MatchdayId = matchday.Id,
            HomeTeamId = globalTeamId,
            AwayTeamId = privateTeam.Id,
            KickoffAt = Factory.TimeProvider.GetUtcNow().AddHours(3),
        });
        Assert.Equal(HttpStatusCode.Created, matchRes.StatusCode);

        // 5. Member joins, sees match, predicts, and gets 403 on custom admin endpoints
        Assert.Equal(HttpStatusCode.OK, (await memberClient.PostAsJsonAsync("/api/pools/join", new JoinPoolRequest
        {
            InviteCode = pool.InviteCode!,
        })).StatusCode);

        var matchesView = (await memberClient.GetFromJsonAsync<PoolMatchesResponse>($"/api/pools/{pool.Id}/matches"))!;
        var match = Assert.Single(matchesView.Matches);
        Assert.Equal("CP4", match.AwayTeamCode);

        Assert.Equal(
            HttpStatusCode.OK,
            (await memberClient.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", new SavePredictionsBatchRequest
            {
                Items = [new PredictionInputItem { MatchId = match.Id, HomeGoals = 2, AwayGoals = 2 }],
            })).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await memberClient.GetAsync($"/api/pools/{pool.Id}/custom/catalog")).StatusCode);

        // 6. Pool admin enters result 2-2 -> audit log created and member earns 5 points in standings
        var catalog = (await ownerClient.GetFromJsonAsync<CustomPoolCatalogResponse>($"/api/pools/{pool.Id}/custom/catalog"))!;
        var customMatch = Assert.Single(catalog.Matches);

        var setRes = await ownerClient.PostAsJsonAsync(
            $"/api/pools/{pool.Id}/custom/matches/{customMatch.Id}/result",
            new SetMatchResultRequest { HomeScore = 2, AwayScore = 2, Version = customMatch.Version });
        Assert.Equal(HttpStatusCode.OK, setRes.StatusCode);

        var standings = (await memberClient.GetFromJsonAsync<PoolStandingsResponse>($"/api/pools/{pool.Id}/standings"))!;
        Assert.Equal(5, standings.Rows.Single(r => r.Username == "free_member").Points);

        // Audit log recorded for the custom match with Manual source
        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
            var audit = await db.MatchAuditLogs.SingleAsync(a => a.MatchId == customMatch.Id);
            Assert.Equal(MatchChangeSource.Manual, audit.Source);
            Assert.Equal(2, audit.NewHomeScore);
            Assert.Equal(2, audit.NewAwayScore);
        }
    }

    private async Task<Guid> SeedGlobalTeamAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
        var team = Team.Create("Real Madrid", "RMA", "#0C2256", Factory.TimeProvider.GetUtcNow()).Value;
        db.Teams.Add(team);
        await db.SaveChangesAsync();
        return team.Id;
    }
}
