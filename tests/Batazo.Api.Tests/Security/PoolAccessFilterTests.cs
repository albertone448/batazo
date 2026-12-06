using System.Security.Claims;
using Batazo.Api.Security;
using Batazo.Api.Tests.Infrastructure;
using Batazo.Domain.Competitions;
using Batazo.Domain.Pools;
using Batazo.Infrastructure.Identity;
using Batazo.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Batazo.Api.Tests.Security;

public sealed class PoolAccessFilterTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Non_member_and_global_admin_not_in_pool_both_receive_404()
    {
        using var adminClient = CreateClient();
        var poolAdmin = await AuthTestHelpers.RegisterAndSignInAsync(adminClient, "padmin@example.com", "padmin");

        using var outsiderClient = CreateClient();
        var outsider = await AuthTestHelpers.RegisterAndSignInAsync(outsiderClient, "outsider@example.com", "outsider");

        using var globalAdminClient = CreateClient();
        var globalAdmin = await AuthTestHelpers.RegisterAndSignInAsync(globalAdminClient, "gadmin_pool@example.com", "gadmin_pool");
        await Factory.AssignRoleAsync(globalAdmin.Id, Roles.Admin);

        var poolId = await SeedPoolAsync(poolAdmin.Id);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
        var filter = new PoolAccessFilter(db);

        // Regular outsider -> 404
        var outsiderCtx = CreateExecutingContext(poolId, outsider.Id, requirePoolAdmin: false);
        var executed = false;
        await filter.OnActionExecutionAsync(outsiderCtx, () =>
        {
            executed = true;
            return Task.FromResult(CreateExecutedContext(outsiderCtx));
        });
        Assert.False(executed);
        var outsiderResult = Assert.IsType<ObjectResult>(outsiderCtx.Result);
        Assert.Equal(StatusCodes.Status404NotFound, outsiderResult.StatusCode);

        // Global admin who is NOT a pool member -> still 404
        var globalAdminCtx = CreateExecutingContext(poolId, globalAdmin.Id, requirePoolAdmin: false, isGlobalAdmin: true);
        await filter.OnActionExecutionAsync(globalAdminCtx, () =>
        {
            executed = true;
            return Task.FromResult(CreateExecutedContext(globalAdminCtx));
        });
        Assert.False(executed);
        var globalResult = Assert.IsType<ObjectResult>(globalAdminCtx.Result);
        Assert.Equal(StatusCodes.Status404NotFound, globalResult.StatusCode);
    }

    [Fact]
    public async Task Regular_member_passes_member_endpoint_but_gets_403_on_pool_admin_endpoint()
    {
        using var adminClient = CreateClient();
        var poolAdmin = await AuthTestHelpers.RegisterAndSignInAsync(adminClient, "padmin2@example.com", "padmin2");

        using var memberClient = CreateClient();
        var member = await AuthTestHelpers.RegisterAndSignInAsync(memberClient, "pmember2@example.com", "pmember2");

        var poolId = await SeedPoolAsync(poolAdmin.Id, member.Id);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
        var filter = new PoolAccessFilter(db);

        // Member on regular pool endpoint -> passes with IsPoolAdmin = false
        var memberCtx = CreateExecutingContext(poolId, member.Id, requirePoolAdmin: false);
        var executed = false;
        await filter.OnActionExecutionAsync(memberCtx, () =>
        {
            executed = true;
            return Task.FromResult(CreateExecutedContext(memberCtx));
        });
        Assert.True(executed);
        var access = memberCtx.HttpContext.GetPoolAccess();
        Assert.Equal(poolId, access.PoolId);
        Assert.False(access.IsPoolAdmin);

        // Member on [RequirePoolAdmin] endpoint -> 403
        var memberAdminCtx = CreateExecutingContext(poolId, member.Id, requirePoolAdmin: true);
        executed = false;
        await filter.OnActionExecutionAsync(memberAdminCtx, () =>
        {
            executed = true;
            return Task.FromResult(CreateExecutedContext(memberAdminCtx));
        });
        Assert.False(executed);
        var forbiddenResult = Assert.IsType<ObjectResult>(memberAdminCtx.Result);
        Assert.Equal(StatusCodes.Status403Forbidden, forbiddenResult.StatusCode);

        // Pool admin on [RequirePoolAdmin] endpoint -> passes with IsPoolAdmin = true
        var adminCtx = CreateExecutingContext(poolId, poolAdmin.Id, requirePoolAdmin: true);
        executed = false;
        await filter.OnActionExecutionAsync(adminCtx, () =>
        {
            executed = true;
            return Task.FromResult(CreateExecutedContext(adminCtx));
        });
        Assert.True(executed);
        Assert.True(adminCtx.HttpContext.GetPoolAccess().IsPoolAdmin);
    }

    private async Task<Guid> SeedPoolAsync(Guid adminUserId, Guid? extraMemberId = null)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
        var now = Factory.TimeProvider.GetUtcNow();

        var comp = Competition.Create("Liga Auth", "2026", CompetitionSource.Manual, now).Value;
        db.Competitions.Add(comp);

        var pool = Pool.Create("Quiniela Auth", comp.Id, adminUserId, InviteCodeGenerator.Generate(), ScoringRules.Default, now).Value;
        db.Pools.Add(pool);
        db.PoolMembers.Add(new PoolMember(pool.Id, adminUserId, now));
        if (extraMemberId.HasValue)
        {
            db.PoolMembers.Add(new PoolMember(pool.Id, extraMemberId.Value, now));
        }

        await db.SaveChangesAsync();
        return pool.Id;
    }

    private static ActionExecutingContext CreateExecutingContext(
        Guid poolId,
        Guid userId,
        bool requirePoolAdmin,
        bool isGlobalAdmin = false)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, userId.ToString()) };
        if (isGlobalAdmin)
        {
            claims.Add(new Claim(ClaimTypes.Role, Roles.Admin));
        }

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test")),
        };

        var routeData = new RouteData();
        routeData.Values["poolId"] = poolId.ToString();

        var descriptor = new ActionDescriptor
        {
            EndpointMetadata = requirePoolAdmin ? [new RequirePoolAdminAttribute()] : [],
        };

        var actionContext = new ActionContext(httpContext, routeData, descriptor);
        return new ActionExecutingContext(actionContext, [], new Dictionary<string, object?>(), controller: new object());
    }

    private static ActionExecutedContext CreateExecutedContext(ActionExecutingContext executing) =>
        new(executing, [], executing.Controller);
}
