using System.Net;
using System.Net.Http.Json;
using Batazo.Api.Contracts.Admin.Competitions;
using Batazo.Api.Contracts.Admin.Matches;
using Batazo.Api.Contracts.Admin.Teams;
using Batazo.Api.Tests.Infrastructure;
using Batazo.Infrastructure.Identity;

namespace Batazo.Api.Tests.Admin;

public sealed class AdminMatchesEndpointsTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    private async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = CreateClient();
        var user = await AuthTestHelpers.RegisterAndSignInAsync(client, "admin_matches@example.com", "admin_matches");
        await Factory.AssignRoleAsync(user.Id, Roles.Admin);
        await AuthTestHelpers.LogoutAsync(client);
        var login = await AuthTestHelpers.LoginAsync(client, "admin_matches@example.com");
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        return client;
    }

    [Fact]
    public async Task Regular_user_gets_403_on_match_endpoints()
    {
        using var client = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(client, "user_matches@example.com", "user_matches");

        var listResponse = await client.GetAsync($"/api/admin/competitions/{Guid.NewGuid()}/matches");
        Assert.Equal(HttpStatusCode.Forbidden, listResponse.StatusCode);

        var createResponse = await client.PostAsJsonAsync(
            $"/api/admin/competitions/{Guid.NewGuid()}/matchdays",
            new CreateMatchdayRequest { IsSpecial = false });
        Assert.Equal(HttpStatusCode.Forbidden, createResponse.StatusCode);
    }

    [Fact]
    public async Task Admin_can_create_matchdays_and_matches_and_validates_rules()
    {
        using var client = await CreateAdminClientAsync();
        var (competitionId, homeTeamId, awayTeamId, outsideTeamId) = await SeedCompetitionWithTeamsAsync(client);

        var md1Res = await client.PostAsJsonAsync(
            $"/api/admin/competitions/{competitionId}/matchdays",
            new CreateMatchdayRequest { IsSpecial = false });
        Assert.Equal(HttpStatusCode.Created, md1Res.StatusCode);
        var md1 = (await md1Res.Content.ReadFromJsonAsync<AdminMatchdayResponse>())!;
        Assert.Equal(1, md1.Order);
        Assert.Equal(1, md1.Number);
        Assert.Equal("Jornada 1", md1.Name);
        Assert.False(md1.IsSpecial);

        var md2Res = await client.PostAsJsonAsync(
            $"/api/admin/competitions/{competitionId}/matchdays",
            new CreateMatchdayRequest { IsSpecial = true, Name = "Final" });
        Assert.Equal(HttpStatusCode.Created, md2Res.StatusCode);
        var md2 = (await md2Res.Content.ReadFromJsonAsync<AdminMatchdayResponse>())!;
        Assert.Equal(2, md2.Order);
        Assert.Null(md2.Number);
        Assert.Equal("Final", md2.Name);
        Assert.True(md2.IsSpecial);

        var futureKickoff = Factory.TimeProvider.GetUtcNow().AddHours(6);

        // Same team rejected
        var sameTeamRes = await client.PostAsJsonAsync(
            $"/api/admin/competitions/{competitionId}/matches",
            new CreateMatchRequest
            {
                MatchdayId = md1.Id,
                HomeTeamId = homeTeamId,
                AwayTeamId = homeTeamId,
                KickoffAt = futureKickoff,
            });
        Assert.Equal(HttpStatusCode.BadRequest, sameTeamRes.StatusCode);
        Assert.Contains("match.same-team", await sameTeamRes.Content.ReadAsStringAsync());

        // Team outside competition rejected
        var outsideRes = await client.PostAsJsonAsync(
            $"/api/admin/competitions/{competitionId}/matches",
            new CreateMatchRequest
            {
                MatchdayId = md1.Id,
                HomeTeamId = homeTeamId,
                AwayTeamId = outsideTeamId,
                KickoffAt = futureKickoff,
            });
        Assert.Equal(HttpStatusCode.NotFound, outsideRes.StatusCode);
        Assert.Contains("competition.team-not-found", await outsideRes.Content.ReadAsStringAsync());

        // Valid match created in UTC
        var createMatchRes = await client.PostAsJsonAsync(
            $"/api/admin/competitions/{competitionId}/matches",
            new CreateMatchRequest
            {
                MatchdayId = md1.Id,
                HomeTeamId = homeTeamId,
                AwayTeamId = awayTeamId,
                KickoffAt = futureKickoff,
            });
        Assert.Equal(HttpStatusCode.Created, createMatchRes.StatusCode);
        var createdMatch = (await createMatchRes.Content.ReadFromJsonAsync<AdminMatchResponse>())!;
        Assert.Equal(TimeSpan.Zero, createdMatch.KickoffAt.Offset);
        Assert.True(createdMatch.CanEditOrDelete);
        Assert.NotEqual(0u, createdMatch.Version);

        // Overview returns defaultMatchdayId
        var overview = (await client.GetFromJsonAsync<AdminCompetitionMatchesResponse>(
            $"/api/admin/competitions/{competitionId}/matches"))!;
        Assert.Equal(md1.Id, overview.DefaultMatchdayId);
        Assert.Equal(2, overview.Matchdays.Count);
        Assert.Single(overview.Matches);
    }

    [Fact]
    public async Task Edit_enforces_optimistic_concurrency_and_blocks_after_kickoff()
    {
        using var client = await CreateAdminClientAsync();
        var (competitionId, homeTeamId, awayTeamId, _) = await SeedCompetitionWithTeamsAsync(client);

        var mdRes = await client.PostAsJsonAsync(
            $"/api/admin/competitions/{competitionId}/matchdays",
            new CreateMatchdayRequest { IsSpecial = false });
        var md = (await mdRes.Content.ReadFromJsonAsync<AdminMatchdayResponse>())!;

        var kickoff = Factory.TimeProvider.GetUtcNow().AddHours(3);
        var createRes = await client.PostAsJsonAsync(
            $"/api/admin/competitions/{competitionId}/matches",
            new CreateMatchRequest
            {
                MatchdayId = md.Id,
                HomeTeamId = homeTeamId,
                AwayTeamId = awayTeamId,
                KickoffAt = kickoff,
            });
        var created = (await createRes.Content.ReadFromJsonAsync<AdminMatchResponse>())!;

        // Valid edit before kickoff
        var updatedKickoff = kickoff.AddMinutes(30);
        var editRes = await client.PutAsJsonAsync(
            $"/api/admin/matches/{created.Id}",
            new UpdateMatchRequest
            {
                MatchdayId = md.Id,
                HomeTeamId = awayTeamId,
                AwayTeamId = homeTeamId,
                KickoffAt = updatedKickoff,
                Version = created.Version,
            });
        Assert.Equal(HttpStatusCode.OK, editRes.StatusCode);
        var edited = (await editRes.Content.ReadFromJsonAsync<AdminMatchResponse>())!;
        Assert.Equal(awayTeamId, edited.HomeTeamId);
        Assert.NotEqual(created.Version, edited.Version);

        // Stale version fails with 409 match.concurrency-conflict
        var staleRes = await client.PutAsJsonAsync(
            $"/api/admin/matches/{created.Id}",
            new UpdateMatchRequest
            {
                MatchdayId = md.Id,
                HomeTeamId = homeTeamId,
                AwayTeamId = awayTeamId,
                KickoffAt = updatedKickoff.AddMinutes(15),
                Version = created.Version,
            });
        Assert.Equal(HttpStatusCode.Conflict, staleRes.StatusCode);
        Assert.Contains("match.concurrency-conflict", await staleRes.Content.ReadAsStringAsync());

        // Advance clock past kickoff -> edit and delete return 409 match.already-started
        Factory.TimeProvider.Advance(TimeSpan.FromHours(4));

        var lateEditRes = await client.PutAsJsonAsync(
            $"/api/admin/matches/{created.Id}",
            new UpdateMatchRequest
            {
                MatchdayId = md.Id,
                HomeTeamId = homeTeamId,
                AwayTeamId = awayTeamId,
                KickoffAt = updatedKickoff.AddHours(2),
                Version = edited.Version,
            });
        Assert.Equal(HttpStatusCode.Conflict, lateEditRes.StatusCode);
        Assert.Contains("match.already-started", await lateEditRes.Content.ReadAsStringAsync());

        var lateDeleteRes = await client.DeleteAsync($"/api/admin/matches/{created.Id}");
        Assert.Equal(HttpStatusCode.Conflict, lateDeleteRes.StatusCode);
        Assert.Contains("match.already-started", await lateDeleteRes.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Admin_can_delete_match_before_kickoff()
    {
        using var client = await CreateAdminClientAsync();
        var (competitionId, homeTeamId, awayTeamId, _) = await SeedCompetitionWithTeamsAsync(client);

        var mdRes = await client.PostAsJsonAsync(
            $"/api/admin/competitions/{competitionId}/matchdays",
            new CreateMatchdayRequest { IsSpecial = false });
        var md = (await mdRes.Content.ReadFromJsonAsync<AdminMatchdayResponse>())!;

        var createRes = await client.PostAsJsonAsync(
            $"/api/admin/competitions/{competitionId}/matches",
            new CreateMatchRequest
            {
                MatchdayId = md.Id,
                HomeTeamId = homeTeamId,
                AwayTeamId = awayTeamId,
                KickoffAt = Factory.TimeProvider.GetUtcNow().AddHours(2),
            });
        var created = (await createRes.Content.ReadFromJsonAsync<AdminMatchResponse>())!;

        var deleteRes = await client.DeleteAsync($"/api/admin/matches/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteRes.StatusCode);

        var overview = (await client.GetFromJsonAsync<AdminCompetitionMatchesResponse>(
            $"/api/admin/competitions/{competitionId}/matches"))!;
        Assert.Empty(overview.Matches);
    }

    private static async Task<(Guid CompetitionId, Guid HomeTeamId, Guid AwayTeamId, Guid OutsideTeamId)>
        SeedCompetitionWithTeamsAsync(HttpClient client)
    {
        var compRes = await client.PostAsJsonAsync(
            "/api/admin/competitions",
            new SaveCompetitionRequest { Name = "Liga Test", Season = "2026" });
        Assert.Equal(HttpStatusCode.Created, compRes.StatusCode);
        var comp = (await compRes.Content.ReadFromJsonAsync<CompetitionDetailResponse>())!;

        var homeId = await CreateTeamAsync(client, "Alajuelense", "LDA", "#C8102E");
        var awayId = await CreateTeamAsync(client, "Saprissa", "SAP", "#5A1846");
        var outsideId = await CreateTeamAsync(client, "Cartaginés", "CSC", "#005EB8");

        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/admin/competitions/{comp.Id}/teams", new AddCompetitionTeamRequest { TeamId = homeId })).StatusCode);

        Assert.Equal(
            HttpStatusCode.OK,
            (await client.PostAsJsonAsync($"/api/admin/competitions/{comp.Id}/teams", new AddCompetitionTeamRequest { TeamId = awayId })).StatusCode);

        return (comp.Id, homeId, awayId, outsideId);
    }

    private static async Task<Guid> CreateTeamAsync(
        HttpClient client,
        string name,
        string code,
        string color)
    {
        var res = await client.PostAsJsonAsync(
            "/api/admin/teams",
            new SaveTeamRequest { Name = name, Code = code, Color = color });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<TeamResponse>())!.Id;
    }
}
