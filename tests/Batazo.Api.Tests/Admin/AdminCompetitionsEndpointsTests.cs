using System.Net;
using System.Net.Http.Json;
using Batazo.Api.Contracts.Admin.Competitions;
using Batazo.Api.Contracts.Admin.Teams;
using Batazo.Api.Tests.Infrastructure;
using Batazo.Domain.Competitions;
using Batazo.Infrastructure.Identity;
using Batazo.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Batazo.Api.Tests.Admin;

public sealed class AdminCompetitionsEndpointsTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    private async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = CreateClient();
        var user = await AuthTestHelpers.RegisterAndSignInAsync(client, "admin_comp@example.com", "admin_comp");
        await Factory.AssignRoleAsync(user.Id, Roles.Admin);
        await AuthTestHelpers.LogoutAsync(client);
        var login = await AuthTestHelpers.LoginAsync(client, "admin_comp@example.com");
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        return client;
    }

    [Fact]
    public async Task Regular_user_gets_403_on_competitions_endpoints()
    {
        using var client = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(client, "user_comp@example.com", "user_comp");

        var response = await client.GetAsync("/api/admin/competitions");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_can_create_competition_and_add_or_remove_teams()
    {
        using var client = await CreateAdminClientAsync();

        var teamResp = await client.PostAsJsonAsync("/api/admin/teams", new
        {
            name = "Saprissa",
            code = "SAP",
            color = "#7B1E3A",
        });
        var team = (await teamResp.Content.ReadFromJsonAsync<TeamResponse>())!;

        var compResp = await client.PostAsJsonAsync("/api/admin/competitions", new
        {
            name = "Primera División",
            season = "Apertura 2026",
        });
        Assert.Equal(HttpStatusCode.Created, compResp.StatusCode);
        var comp = (await compResp.Content.ReadFromJsonAsync<CompetitionDetailResponse>())!;

        var addResp = await client.PostAsJsonAsync($"/api/admin/competitions/{comp.Id}/teams", new
        {
            teamId = team.Id,
        });
        Assert.Equal(HttpStatusCode.OK, addResp.StatusCode);
        var withTeam = (await addResp.Content.ReadFromJsonAsync<CompetitionDetailResponse>())!;
        Assert.Single(withTeam.Teams, t => t.TeamId == team.Id);

        var removeResp = await client.DeleteAsync($"/api/admin/competitions/{comp.Id}/teams/{team.Id}");
        Assert.Equal(HttpStatusCode.OK, removeResp.StatusCode);
        var withoutTeam = (await removeResp.Content.ReadFromJsonAsync<CompetitionDetailResponse>())!;
        Assert.Empty(withoutTeam.Teams);
    }

    [Fact]
    public async Task Adding_two_teams_with_same_code_returns_409()
    {
        using var client = await CreateAdminClientAsync();

        var team1 = (await (await client.PostAsJsonAsync("/api/admin/teams", new
        {
            name = "Saprissa",
            code = "SAP",
            color = "#7B1E3A",
        })).Content.ReadFromJsonAsync<TeamResponse>())!;

        var team2 = (await (await client.PostAsJsonAsync("/api/admin/teams", new
        {
            name = "San Pedro",
            code = "SAP",
            color = "#112233",
        })).Content.ReadFromJsonAsync<TeamResponse>())!;

        var comp = (await (await client.PostAsJsonAsync("/api/admin/competitions", new
        {
            name = "Primera División",
            season = "Apertura 2026",
        })).Content.ReadFromJsonAsync<CompetitionDetailResponse>())!;

        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/admin/competitions/{comp.Id}/teams", new { teamId = team1.Id })).StatusCode);

        var duplicateCode = await client.PostAsJsonAsync($"/api/admin/competitions/{comp.Id}/teams", new
        {
            teamId = team2.Id,
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicateCode.StatusCode);
    }

    [Fact]
    public async Task Removing_team_with_matches_in_competition_returns_409()
    {
        using var client = await CreateAdminClientAsync();
        var now = Factory.TimeProvider.GetUtcNow();
        Guid compId;
        Guid homeId;

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
            var home = Team.Create("Saprissa", "SAP", "#7B1E3A", now).Value;
            var away = Team.Create("Alajuelense", "LDA", "#D61F26", now).Value;
            var comp = Competition.Create("Primera", "Apertura 2026", CompetitionSource.Manual, now).Value;
            comp.AddTeam(home);
            comp.AddTeam(away);
            var md = comp.AddNumberedMatchday();
            var match = Match.Create(comp.Id, md.Id, home.Id, away.Id, now.AddDays(1)).Value;
            compId = comp.Id;
            homeId = home.Id;

            db.Teams.AddRange(home, away);
            db.Competitions.Add(comp);
            db.Matches.Add(match);
            await db.SaveChangesAsync();
        }

        var blocked = await client.DeleteAsync($"/api/admin/competitions/{compId}/teams/{homeId}");
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
    }
}
