using System.Security.Claims;
using Batazo.Api.Contracts.Pools;
using Batazo.Api.Errors;
using Batazo.Api.Security;
using Batazo.Domain.Competitions;
using Batazo.Domain.Pools;
using Batazo.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Batazo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/pools")]
public sealed class PoolsController(
    BatazoDbContext db,
    TimeProvider timeProvider) : ControllerBase
{
    private const int MaxInviteCodeAttempts = 5;

    [HttpPost]
    public async Task<IActionResult> Create(
        CreatePoolRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        var competition = await db.Competitions
            .AsNoTracking()
            .Where(c => c.Id == request.CompetitionId)
            .Select(c => new { c.Id, c.Name, c.Season, c.IsArchived })
            .SingleOrDefaultAsync(cancellationToken);

        if (competition is null)
        {
            return CompetitionErrors.CompetitionNotFound.ToProblemResult(HttpContext);
        }

        if (competition.IsArchived)
        {
            return PoolErrors.CompetitionArchived.ToProblemResult(HttpContext);
        }

        var scoringRules = ScoringRules.Create(
            request.ExactPoints,
            request.DifferencePoints,
            request.OutcomePoints);

        if (scoringRules.IsFailure)
        {
            return scoringRules.Error!.ToProblemResult(HttpContext);
        }

        var now = timeProvider.GetUtcNow();

        for (var attempt = 0; attempt < MaxInviteCodeAttempts; attempt++)
        {
            var inviteCode = InviteCodeGenerator.Generate();
            var created = Pool.Create(
                request.Name,
                competition.Id,
                userId,
                inviteCode,
                scoringRules.Value,
                now);

            if (created.IsFailure)
            {
                return created.Error!.ToProblemResult(HttpContext);
            }

            var pool = created.Value;
            var membership = new PoolMember(pool.Id, userId, now);

            db.Pools.Add(pool);
            db.PoolMembers.Add(membership);

            try
            {
                await db.SaveChangesAsync(cancellationToken);

                var response = new PoolDetailResponse(
                    pool.Id,
                    pool.Name,
                    competition.Id,
                    competition.Name,
                    competition.Season,
                    IsAdmin: true,
                    pool.InviteCode,
                    MemberCount: 1,
                    new ScoringRulesResponse(
                        pool.ScoringRules.ExactPoints,
                        pool.ScoringRules.DifferencePoints,
                        pool.ScoringRules.OutcomePoints),
                    pool.CreatedAt);

                return Created($"/api/pools/{pool.Id}", response);
            }
            catch (DbUpdateException ex) when (PostgresErrorHelper.IsUniqueViolation(ex, "ix_pools_invite_code"))
            {
                db.ChangeTracker.Clear();
            }
        }

        return PoolErrors.InviteCodeGenerationFailed.ToProblemResult(HttpContext);
    }

    [HttpPost("join")]
    [EnableRateLimiting(RateLimitPolicies.PoolJoin)]
    public async Task<IActionResult> Join(
        JoinPoolRequest request,
        CancellationToken cancellationToken)
    {
        var normalizedCode = new string((request.InviteCode ?? string.Empty).Where(char.IsDigit).ToArray());
        if (!InviteCodeGenerator.IsValid(normalizedCode))
        {
            return PoolErrors.InvalidInviteCode.ToProblemResult(HttpContext);
        }

        var pool = await db.Pools
            .AsNoTracking()
            .Where(p => p.InviteCode == normalizedCode)
            .Select(p => new { p.Id, p.Name })
            .SingleOrDefaultAsync(cancellationToken);

        if (pool is null)
        {
            return PoolErrors.InvalidInviteCode.ToProblemResult(HttpContext);
        }

        var userId = GetCurrentUserId();
        var alreadyMember = await db.PoolMembers
            .AsNoTracking()
            .AnyAsync(pm => pm.PoolId == pool.Id && pm.UserId == userId, cancellationToken);

        if (alreadyMember)
        {
            return Ok(new JoinPoolResponse(pool.Id, pool.Name, AlreadyMember: true));
        }

        db.PoolMembers.Add(new PoolMember(pool.Id, userId, timeProvider.GetUtcNow()));

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return Ok(new JoinPoolResponse(pool.Id, pool.Name, AlreadyMember: false));
        }
        catch (DbUpdateException ex) when (PostgresErrorHelper.IsUniqueViolation(ex))
        {
            return Ok(new JoinPoolResponse(pool.Id, pool.Name, AlreadyMember: true));
        }
    }

    private Guid GetCurrentUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
