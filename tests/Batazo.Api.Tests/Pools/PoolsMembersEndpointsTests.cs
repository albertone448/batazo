using System.Net;
using System.Net.Http.Json;
using Batazo.Api.Contracts.Pools;
using Batazo.Api.Tests.Infrastructure;
using Batazo.Domain.Competitions;
using Batazo.Domain.Pools;
using Batazo.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Batazo.Api.Tests.Pools;

public sealed class PoolsMembersEndpointsTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Admin_can_regenerate_code_and_remove_members_with_audit_and_member_can_leave()
    {
        var competitionId = await SeedCompetitionAsync();

        using var adminClient = CreateClient();
        var adminUser = await AuthTestHelpers.RegisterAndSignInAsync(adminClient, "m_admin@example.com", "m_admin");

        var pool = (await (await adminClient.PostAsJsonAsync("/api/pools", new CreatePoolRequest
        {
            Name = "Quiniela Miembros",
            CompetitionId = competitionId,
        })).Content.ReadFromJsonAsync<PoolDetailResponse>())!;

        using var member1Client = CreateClient();
        var member1 = await AuthTestHelpers.RegisterAndSignInAsync(member1Client, "m_one@example.com", "m_one");
        Assert.Equal(HttpStatusCode.OK, (await member1Client.PostAsJsonAsync("/api/pools/join", new JoinPoolRequest { InviteCode = pool.InviteCode! })).StatusCode);

        using var member2Client = CreateClient();
        var member2 = await AuthTestHelpers.RegisterAndSignInAsync(member2Client, "m_two@example.com", "m_two");
        Assert.Equal(HttpStatusCode.OK, (await member2Client.PostAsJsonAsync("/api/pools/join", new JoinPoolRequest { InviteCode = pool.InviteCode! })).StatusCode);

        // Regular member gets 403 on regenerate and kick
        Assert.Equal(HttpStatusCode.Forbidden, (await member1Client.PostAsync($"/api/pools/{pool.Id}/invite-code/regenerate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await member1Client.DeleteAsync($"/api/pools/{pool.Id}/members/{member2.Id}")).StatusCode);

        // Admin cannot leave or kick self -> 409
        Assert.Equal(HttpStatusCode.Conflict, (await adminClient.PostAsync($"/api/pools/{pool.Id}/leave", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await adminClient.DeleteAsync($"/api/pools/{pool.Id}/members/{adminUser.Id}")).StatusCode);

        // Admin regenerates invite code -> old code fails, new code works
        var regenRes = await adminClient.PostAsync($"/api/pools/{pool.Id}/invite-code/regenerate", null);
        Assert.Equal(HttpStatusCode.OK, regenRes.StatusCode);
        var regenerated = (await regenRes.Content.ReadFromJsonAsync<InviteCodeResponse>())!;
        Assert.NotEqual(pool.InviteCode, regenerated.InviteCode);

        // Admin kicks member1 -> 204, member1 loses access (404), audit recorded
        var kickRes = await adminClient.DeleteAsync($"/api/pools/{pool.Id}/members/{member1.Id}");
        Assert.Equal(HttpStatusCode.NoContent, kickRes.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await member1Client.GetAsync($"/api/pools/{pool.Id}")).StatusCode);

        // Member1 cannot rejoin with old code, can rejoin with new code
        Assert.Equal(HttpStatusCode.NotFound, (await member1Client.PostAsJsonAsync("/api/pools/join", new JoinPoolRequest { InviteCode = pool.InviteCode! })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await member1Client.PostAsJsonAsync("/api/pools/join", new JoinPoolRequest { InviteCode = regenerated.InviteCode })).StatusCode);

        // Member2 leaves -> 204, loses access (404), audit recorded
        var leaveRes = await member2Client.PostAsync($"/api/pools/{pool.Id}/leave", null);
        Assert.Equal(HttpStatusCode.NoContent, leaveRes.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await member2Client.GetAsync($"/api/pools/{pool.Id}")).StatusCode);

        // Verify audits in PostgreSQL
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
        var audits = await db.PoolMembershipAudits.Where(a => a.PoolId == pool.Id).ToListAsync();
        Assert.Contains(audits, a => a.UserId == member1.Id && a.Action == PoolMembershipAuditAction.Removed && a.PerformedByUserId == adminUser.Id);
        Assert.Contains(audits, a => a.UserId == member2.Id && a.Action == PoolMembershipAuditAction.Left && a.PerformedByUserId == member2.Id);
    }

    private async Task<Guid> SeedCompetitionAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
        var comp = Competition.Create("Liga Members", "2026", CompetitionSource.Manual, Factory.TimeProvider.GetUtcNow()).Value;
        db.Competitions.Add(comp);
        await db.SaveChangesAsync();
        return comp.Id;
    }
}
