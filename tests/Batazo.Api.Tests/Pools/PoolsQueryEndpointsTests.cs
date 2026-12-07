using System.Net;
using System.Net.Http.Json;
using Batazo.Api.Contracts.Pools;
using Batazo.Api.Tests.Infrastructure;
using Batazo.Domain.Competitions;
using Batazo.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Batazo.Api.Tests.Pools;

public sealed class PoolsQueryEndpointsTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task My_pools_and_detail_enforce_membership_and_hide_invite_code_from_non_admins()
    {
        var competitionId = await SeedCompetitionAsync();

        using var ownerClient = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(ownerClient, "q_owner@example.com", "q_owner");

        var createRes = await ownerClient.PostAsJsonAsync("/api/pools", new CreatePoolRequest
        {
            Name = "Quiniela Familia",
            CompetitionId = competitionId,
        });
        var created = (await createRes.Content.ReadFromJsonAsync<PoolDetailResponse>())!;

        using var memberClient = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(memberClient, "q_member@example.com", "q_member");
        var joinRes = await memberClient.PostAsJsonAsync("/api/pools/join", new JoinPoolRequest { InviteCode = created.InviteCode! });
        Assert.Equal(HttpStatusCode.OK, joinRes.StatusCode);

        using var outsiderClient = CreateClient();
        await AuthTestHelpers.RegisterAndSignInAsync(outsiderClient, "q_outsider@example.com", "q_outsider");

        // Owner sees 1 pool and gets inviteCode in detail
        var ownerList = (await ownerClient.GetFromJsonAsync<List<PoolSummaryResponse>>("/api/pools"))!;
        Assert.Single(ownerList);
        Assert.Equal(2, ownerList[0].MemberCount);
        Assert.True(ownerList[0].IsAdmin);

        var ownerDetail = (await ownerClient.GetFromJsonAsync<PoolDetailResponse>($"/api/pools/{created.Id}"))!;
        Assert.True(ownerDetail.IsAdmin);
        Assert.Equal(created.InviteCode, ownerDetail.InviteCode);

        // Member sees 1 pool and gets inviteCode == null in detail
        var memberList = (await memberClient.GetFromJsonAsync<List<PoolSummaryResponse>>("/api/pools"))!;
        Assert.Single(memberList);
        Assert.False(memberList[0].IsAdmin);

        var memberDetail = (await memberClient.GetFromJsonAsync<PoolDetailResponse>($"/api/pools/{created.Id}"))!;
        Assert.False(memberDetail.IsAdmin);
        Assert.Null(memberDetail.InviteCode);

        // Outsider sees 0 pools and gets 404 on detail
        var outsiderList = (await outsiderClient.GetFromJsonAsync<List<PoolSummaryResponse>>("/api/pools"))!;
        Assert.Empty(outsiderList);

        var outsiderDetailRes = await outsiderClient.GetAsync($"/api/pools/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, outsiderDetailRes.StatusCode);
    }

    private async Task<Guid> SeedCompetitionAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
        var comp = Competition.Create("Liga Query", "2026", CompetitionSource.Manual, Factory.TimeProvider.GetUtcNow()).Value;
        db.Competitions.Add(comp);
        await db.SaveChangesAsync();
        return comp.Id;
    }
}
