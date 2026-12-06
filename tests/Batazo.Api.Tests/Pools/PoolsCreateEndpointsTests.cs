using System.Net;
using System.Net.Http.Json;
using Batazo.Api.Contracts.Pools;
using Batazo.Api.Tests.Infrastructure;
using Batazo.Domain.Competitions;
using Batazo.Domain.Pools;
using Batazo.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Batazo.Api.Tests.Pools;

public sealed class PoolsCreateEndpointsTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Authenticated_user_lists_only_active_competitions_and_creates_pool()
    {
        var (activeId, archivedId) = await SeedCompetitionsAsync();

        using var client = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(client, "creator@example.com", "creator");

        var active = (await client.GetFromJsonAsync<List<ActiveCompetitionOptionResponse>>("/api/competitions/active"))!;
        Assert.Single(active, c => c.Id == activeId);
        Assert.DoesNotContain(active, c => c.Id == archivedId);

        // Create pool with default rules
        var createRes = await client.PostAsJsonAsync("/api/pools", new CreatePoolRequest
        {
            Name = "Quiniela Amigos",
            CompetitionId = activeId,
        });
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var created = (await createRes.Content.ReadFromJsonAsync<PoolDetailResponse>())!;
        Assert.Equal("Quiniela Amigos", created.Name);
        Assert.True(created.IsAdmin);
        Assert.True(InviteCodeGenerator.IsValid(created.InviteCode));
        Assert.Equal(1, created.MemberCount);
        Assert.Equal(5, created.ScoringRules.ExactPoints);
        Assert.Equal(3, created.ScoringRules.DifferencePoints);
        Assert.Equal(1, created.ScoringRules.OutcomePoints);

        // Reject invalid scoring rules
        var badRulesRes = await client.PostAsJsonAsync("/api/pools", new CreatePoolRequest
        {
            Name = "Mala",
            CompetitionId = activeId,
            ExactPoints = 2,
            DifferencePoints = 4,
            OutcomePoints = 1,
        });
        Assert.Equal(HttpStatusCode.BadRequest, badRulesRes.StatusCode);
        Assert.Contains("pool.scoring-rules-invalid", await badRulesRes.Content.ReadAsStringAsync());

        // Reject archived competition
        var archivedRes = await client.PostAsJsonAsync("/api/pools", new CreatePoolRequest
        {
            Name = "Archivada",
            CompetitionId = archivedId,
        });
        Assert.Equal(HttpStatusCode.Conflict, archivedRes.StatusCode);
        Assert.Contains("pool.competition-archived", await archivedRes.Content.ReadAsStringAsync());
    }

    private async Task<(Guid ActiveId, Guid ArchivedId)> SeedCompetitionsAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
        var now = Factory.TimeProvider.GetUtcNow();

        var active = Competition.Create("Liga Activa", "2026", CompetitionSource.Manual, now).Value;
        var archived = Competition.Create("Liga Vieja", "2025", CompetitionSource.Manual, now).Value;
        archived.Archive();

        db.Competitions.AddRange(active, archived);
        await db.SaveChangesAsync();
        return (active.Id, archived.Id);
    }
}
