using System.Security.Claims;
using Batazo.Api.Errors;
using Batazo.Domain.Pools;
using Batazo.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace Batazo.Api.Security;

public sealed record PoolAccessContext(
    Guid PoolId,
    Guid CompetitionId,
    Guid AdminUserId,
    Guid CurrentUserId)
{
    public bool IsPoolAdmin => AdminUserId == CurrentUserId;
}

/// <summary>
/// Marks an action or controller as requiring the pool administrator role on the
/// <c>{poolId}</c> route parameter. Membership is already enforced globally by <see cref="PoolAccessFilter"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequirePoolAdminAttribute : Attribute;

public static class PoolAccessHttpContextExtensions
{
    internal const string ContextKey = "__BatazoPoolAccess";

    public static PoolAccessContext GetPoolAccess(this HttpContext httpContext)
    {
        if (httpContext.Items.TryGetValue(ContextKey, out var value) && value is PoolAccessContext access)
        {
            return access;
        }

        throw new InvalidOperationException(
            "PoolAccessContext is only available on routes containing a {poolId} parameter.");
    }
}

/// <summary>
/// Global fail-closed authorization filter for every endpoint with a <c>{poolId}</c> route value.
/// Prevents BOLA/IDOR by enforcing pool membership before any action runs and returning 404 for
/// non-members (without leaking whether the pool exists) and 403 for non-admins on
/// <see cref="RequirePoolAdminAttribute"/> endpoints. Global Admin does not bypass this check.
/// </summary>
public sealed class PoolAccessFilter(BatazoDbContext db) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!context.RouteData.Values.TryGetValue("poolId", out var rawPoolId))
        {
            await next();
            return;
        }

        var httpContext = context.HttpContext;
        var rawUserId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(rawUserId, out var currentUserId))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        if (!Guid.TryParse(rawPoolId?.ToString(), out var poolId))
        {
            context.Result = PoolErrors.PoolNotFound.ToProblemResult(httpContext);
            return;
        }

        var access = await db.Pools
            .AsNoTracking()
            .Where(p => p.Id == poolId
                && db.PoolMembers.Any(pm => pm.PoolId == p.Id && pm.UserId == currentUserId))
            .Select(p => new { p.Id, p.CompetitionId, p.AdminUserId })
            .SingleOrDefaultAsync(httpContext.RequestAborted);

        if (access is null)
        {
            context.Result = PoolErrors.PoolNotFound.ToProblemResult(httpContext);
            return;
        }

        var requiresPoolAdmin = context.ActionDescriptor.EndpointMetadata
            .OfType<RequirePoolAdminAttribute>()
            .Any();

        if (requiresPoolAdmin && access.AdminUserId != currentUserId)
        {
            context.Result = PoolErrors.NotPoolAdmin.ToProblemResult(httpContext);
            return;
        }

        httpContext.Items[PoolAccessHttpContextExtensions.ContextKey] = new PoolAccessContext(
            access.Id,
            access.CompetitionId,
            access.AdminUserId,
            currentUserId);

        await next();
    }
}
