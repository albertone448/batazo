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

namespace Batazo.Api.Tests.Security;

public sealed class AuthorizationMatrixTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Authorization_boundaries_enforce_404_for_outsiders_and_403_for_wrong_roles()
    {
        var (competitionId, matchId, version) = await SeedCompetitionAndMatchAsync();

        using var poolAdminClient = CreateClient();
        var poolAdmin = await AuthTestHelpers.RegisterAndSignInAsync(poolAdminClient, "authz_padmin@example.com", "authz_padmin");

        using var memberClient = CreateClient();
        var member = await AuthTestHelpers.RegisterAndSignInAsync(memberClient, "authz_member@example.com", "authz_member");

        using var outsiderClient = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(outsiderClient, "authz_outsider@example.com", "authz_outsider");

        using var globalAdminOutsiderClient = CreateClient();
        var globalAdmin = await AuthTestHelpers.RegisterAndSignInAsync(globalAdminOutsiderClient, "authz_gadmin@example.com", "authz_gadmin");
        await Factory.AssignRoleAsync(globalAdmin.Id, Roles.Admin);
        await AuthTestHelpers.LogoutAsync(globalAdminOutsiderClient);
        Assert.Equal(HttpStatusCode.NoContent, (await AuthTestHelpers.LoginAsync(globalAdminOutsiderClient, "authz_gadmin@example.com")).StatusCode);

        var pool = (await (await poolAdminClient.PostAsJsonAsync("/api/pools", new CreatePoolRequest
        {
            Name = "Quiniela Autorización",
            CompetitionId = competitionId,
        })).Content.ReadFromJsonAsync<PoolDetailResponse>())!;

        Assert.Equal(HttpStatusCode.OK, (await memberClient.PostAsJsonAsync("/api/pools/join", new JoinPoolRequest
        {
            InviteCode = pool.InviteCode!,
        })).StatusCode);

        // 1. Both a regular outsider and a global Admin who is NOT a member get 404 on every pool endpoint.
        foreach (var nonMember in new[] { outsiderClient, globalAdminOutsiderClient })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await nonMember.GetAsync($"/api/pools/{pool.Id}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await nonMember.GetAsync($"/api/pools/{pool.Id}/members")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await nonMember.GetAsync($"/api/pools/{pool.Id}/matches")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await nonMember.GetAsync($"/api/pools/{pool.Id}/standings")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await nonMember.GetAsync($"/api/pools/{pool.Id}/matches/{matchId}/predictions")).StatusCode);
            Assert.Equal(
                HttpStatusCode.NotFound,
                (await nonMember.PutAsJsonAsync($"/api/pools/{pool.Id}/predictions", new SavePredictionsBatchRequest
                {
                    Items = [new PredictionInputItem { MatchId = matchId, HomeGoals = 1, AwayGoals = 0 }],
                })).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await nonMember.PostAsync($"/api/pools/{pool.Id}/invite-code/regenerate", null)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await nonMember.DeleteAsync($"/api/pools/{pool.Id}/members/{member.Id}")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await nonMember.PostAsync($"/api/pools/{pool.Id}/leave", null)).StatusCode);
        }

        // 2. Regular pool member sees pool without invite code and gets 403 on pool-admin endpoints.
        var memberDetail = (await memberClient.GetFromJsonAsync<PoolDetailResponse>($"/api/pools/{pool.Id}"))!;
        Assert.False(memberDetail.IsAdmin);
        Assert.Null(memberDetail.InviteCode);
        Assert.Equal(HttpStatusCode.OK, (await memberClient.GetAsync($"/api/pools/{pool.Id}/standings")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await memberClient.PostAsync($"/api/pools/{pool.Id}/invite-code/regenerate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await memberClient.DeleteAsync($"/api/pools/{pool.Id}/members/{poolAdmin.Id}")).StatusCode);

        // 3. Pool admin (not global Admin) gets 403 on all global admin endpoints.
        Assert.Equal(HttpStatusCode.Forbidden, (await poolAdminClient.GetAsync("/api/admin/teams")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await poolAdminClient.GetAsync("/api/admin/competitions")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await poolAdminClient.PostAsJsonAsync($"/api/admin/matches/{matchId}/result", new SetMatchResultRequest
            {
                HomeScore = 1,
                AwayScore = 0,
                Version = version,
            })).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await poolAdminClient.PostAsJsonAsync($"/api/admin/matches/{matchId}/status", new ChangeMatchStatusRequest
            {
                Action = "Cancel",
                Version = version,
            })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await poolAdminClient.GetAsync($"/api/admin/matches/{matchId}/audit")).StatusCode);
    }

    private async Task<(Guid CompetitionId, Guid MatchId, uint Version)> SeedCompetitionAndMatchAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
        var now = Factory.TimeProvider.GetUtcNow();

        var t1 = Team.Create("Authz Uno", "AU1", "#0C2256", now).Value;
        var t2 = Team.Create("Authz Dos", "AU2", "#B42318", now).Value;
        db.Teams.AddRange(t1, t2);

        var comp = Competition.Create("Copa Authz", "2026", CompetitionSource.Manual, now).Value;
        comp.AddTeam(t1);
        comp.AddTeam(t2);
        var md = comp.AddNumberedMatchday();
        var match = Match.Create(comp.Id, md.Id, t1.Id, t2.Id, now.AddHours(2)).Value;

        db.Competitions.Add(comp);
        db.Matchdays.Add(md);
        db.Matches.Add(match);
        await db.SaveChangesAsync();

        var version = await db.Matches.AsNoTracking().Where(m => m.Id == match.Id).Select(m => m.Version).SingleAsync();
        return (comp.Id, match.Id, version);
    }
}
