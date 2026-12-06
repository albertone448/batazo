using System.Net;
using System.Net.Http.Json;
using Batazo.Api.Contracts.Admin.Teams;
using Batazo.Api.Tests.Infrastructure;
using Batazo.Domain.Competitions;
using Batazo.Infrastructure.Identity;
using Batazo.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Batazo.Api.Tests.Admin;

public sealed class AdminTeamsEndpointsTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    private async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = CreateClient();
        var user = await AuthTestHelpers.RegisterAndSignInAsync(client, "admin_teams@example.com", "admin_teams");
        await Factory.AssignRoleAsync(user.Id, Roles.Admin);
        await AuthTestHelpers.LogoutAsync(client);
        var login = await AuthTestHelpers.LoginAsync(client, "admin_teams@example.com");
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        return client;
    }

    [Fact]
    public async Task Regular_user_gets_403_on_teams_endpoints()
    {
        using var client = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(client, "user_teams@example.com", "user_teams");

        var response = await client.GetAsync("/api/admin/teams");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_can_create_list_edit_and_delete_team_without_matches()
    {
        using var client = await CreateAdminClientAsync();

        var createdResp = await client.PostAsJsonAsync("/api/admin/teams", new
        {
            name = "Deportivo Saprissa",
            code = "sap",
            color = "#7b1e3a",
        });
        Assert.Equal(HttpStatusCode.Created, createdResp.StatusCode);

        var created = await createdResp.Content.ReadFromJsonAsync<TeamResponse>();
        Assert.NotNull(created);
        Assert.Equal("SAP", created.Code);
        Assert.Equal("#7B1E3A", created.Color);

        var updateResp = await client.PutAsJsonAsync($"/api/admin/teams/{created.Id}", new
        {
            name = "Saprissa",
            code = "DEP",
            color = "#660022",
        });
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);
        var updated = await updateResp.Content.ReadFromJsonAsync<TeamResponse>();
        Assert.Equal(("Saprissa", "DEP", "#660022"), (updated!.Name, updated.Code, updated.Color));

        var deleteResp = await client.DeleteAsync($"/api/admin/teams/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, deleteResp.StatusCode);
        var deleted = await deleteResp.Content.ReadFromJsonAsync<DeleteTeamResponse>();
        Assert.False(deleted!.Archived);

        var list = await client.GetFromJsonAsync<List<TeamResponse>>("/api/admin/teams");
        Assert.Empty(list!);
    }

    [Fact]
    public async Task Deleting_team_with_matches_archives_it_instead_of_deleting()
    {
        using var client = await CreateAdminClientAsync();
        var now = Factory.TimeProvider.GetUtcNow();
        Guid teamId;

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
            teamId = home.Id;

            db.Teams.AddRange(home, away);
            db.Competitions.Add(comp);
            db.Matches.Add(match);
            await db.SaveChangesAsync();
        }

        var deleteResp = await client.DeleteAsync($"/api/admin/teams/{teamId}");
        Assert.Equal(HttpStatusCode.OK, deleteResp.StatusCode);
        var deleted = await deleteResp.Content.ReadFromJsonAsync<DeleteTeamResponse>();
        Assert.True(deleted!.Archived);

        var list = await client.GetFromJsonAsync<List<TeamResponse>>("/api/admin/teams");
        var archivedTeam = Assert.Single(list!, t => t.Id == teamId);
        Assert.True(archivedTeam.IsArchived);
        Assert.True(archivedTeam.HasMatches);
    }

    [Fact]
    public async Task Editing_team_code_rejects_conflict_in_shared_competition()
    {
        using var client = await CreateAdminClientAsync();
        var now = Factory.TimeProvider.GetUtcNow();
        Guid awayId;

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
            var home = Team.Create("Saprissa", "SAP", "#7B1E3A", now).Value;
            var away = Team.Create("Alajuelense", "LDA", "#D61F26", now).Value;
            var comp = Competition.Create("Primera", "Apertura 2026", CompetitionSource.Manual, now).Value;
            comp.AddTeam(home);
            comp.AddTeam(away);
            awayId = away.Id;

            db.Teams.AddRange(home, away);
            db.Competitions.Add(comp);
            await db.SaveChangesAsync();
        }

        var conflictResp = await client.PutAsJsonAsync($"/api/admin/teams/{awayId}", new
        {
            name = "Alajuelense",
            code = "SAP",
            color = "#D61F26",
        });

        Assert.Equal(HttpStatusCode.Conflict, conflictResp.StatusCode);
    }
}
