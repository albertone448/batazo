using System.Net;
using System.Net.Http.Json;
using Batazo.Api.Contracts.Pools;
using Batazo.Api.Tests.Infrastructure;
using Batazo.Domain.Competitions;
using Batazo.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Batazo.Api.Tests.Pools;

public sealed class PoolsJoinEndpointsTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task User_can_join_with_valid_code_and_duplicate_join_is_idempotent()
    {
        var competitionId = await SeedCompetitionAsync();

        using var ownerClient = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(ownerClient, "join_owner@example.com", "join_owner");

        var createRes = await ownerClient.PostAsJsonAsync("/api/pools", new CreatePoolRequest
        {
            Name = "Quiniela Oficina",
            CompetitionId = competitionId,
        });
        var pool = (await createRes.Content.ReadFromJsonAsync<PoolDetailResponse>())!;

        using var guestClient = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(guestClient, "join_guest@example.com", "join_guest");

        // Invalid code -> 404
        var badRes = await guestClient.PostAsJsonAsync("/api/pools/join", new JoinPoolRequest { InviteCode = "00000000" });
        Assert.Equal(HttpStatusCode.NotFound, badRes.StatusCode);
        Assert.Contains("pool.invalid-invite-code", await badRes.Content.ReadAsStringAsync());

        // Valid code -> 200 AlreadyMember = false
        var joinRes = await guestClient.PostAsJsonAsync("/api/pools/join", new JoinPoolRequest { InviteCode = pool.InviteCode! });
        Assert.Equal(HttpStatusCode.OK, joinRes.StatusCode);
        var joined = (await joinRes.Content.ReadFromJsonAsync<JoinPoolResponse>())!;
        Assert.Equal(pool.Id, joined.PoolId);
        Assert.False(joined.AlreadyMember);

        // Repeat join -> 200 AlreadyMember = true (never 500)
        var repeatRes = await guestClient.PostAsJsonAsync("/api/pools/join", new JoinPoolRequest { InviteCode = pool.InviteCode! });
        Assert.Equal(HttpStatusCode.OK, repeatRes.StatusCode);
        var repeated = (await repeatRes.Content.ReadFromJsonAsync<JoinPoolResponse>())!;
        Assert.True(repeated.AlreadyMember);
    }

    [Fact]
    public async Task Join_endpoint_is_rate_limited_after_10_attempts()
    {
        using var client = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(client, "join_rl@example.com", "join_rl");

        for (var i = 0; i < 10; i++)
        {
            var res = await client.PostAsJsonAsync("/api/pools/join", new JoinPoolRequest { InviteCode = "99999999" });
            Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
        }

        var limited = await client.PostAsJsonAsync("/api/pools/join", new JoinPoolRequest { InviteCode = "99999999" });
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.Contains("rate-limit.exceeded", await limited.Content.ReadAsStringAsync());
    }

    private async Task<Guid> SeedCompetitionAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
        var comp = Competition.Create("Liga Join", "2026", CompetitionSource.Manual, Factory.TimeProvider.GetUtcNow()).Value;
        db.Competitions.Add(comp);
        await db.SaveChangesAsync();
        return comp.Id;
    }
}
