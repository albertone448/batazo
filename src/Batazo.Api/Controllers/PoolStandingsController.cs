using Batazo.Api.Contracts.Pools;
using Batazo.Api.Security;
using Batazo.Domain.Pools;
using Batazo.Domain.Predictions;
using Batazo.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Batazo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/pools/{poolId:guid}/standings")]
public sealed class PoolStandingsController(BatazoDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PoolStandingsResponse>> GetStandings(
        Guid poolId,
        [FromQuery] Guid? matchdayId,
        CancellationToken cancellationToken)
    {
        var access = HttpContext.GetPoolAccess();

        if (!matchdayId.HasValue)
        {
            var isFinalized = await db.Pools
                .AsNoTracking()
                .Where(p => p.Id == poolId)
                .Select(p => p.FinalizedAt != null)
                .SingleOrDefaultAsync(cancellationToken);

            if (isFinalized)
            {
                var frozenRows = await db.PoolFinalStandings
                    .AsNoTracking()
                    .Where(s => s.PoolId == poolId)
                    .OrderBy(s => s.Position)
                    .ThenBy(s => s.Username)
                    .Select(s => new PoolStandingRowResponse(
                        s.Position,
                        s.UserId,
                        s.Username,
                        s.Points,
                        s.ExactCount,
                        s.DifferenceCount,
                        s.PredictedCount,
                        s.UserId == access.CurrentUserId))
                    .ToListAsync(cancellationToken);

                return Ok(new PoolStandingsResponse(null, frozenRows));
            }
        }

        var filteredPredictions =
            from p in db.Predictions.AsNoTracking()
            join m in db.Matches.AsNoTracking() on p.MatchId equals m.Id
            where p.PoolId == poolId
                  && m.CompetitionId == access.CompetitionId
                  && (!matchdayId.HasValue || m.MatchdayId == matchdayId.Value)
            select new { p.UserId, p.Points, p.HitType };

        var rawEntries = await (
                from pm in db.PoolMembers.AsNoTracking()
                join u in db.Users.AsNoTracking() on pm.UserId equals u.Id
                where pm.PoolId == poolId
                select new StandingEntryInput(
                    pm.UserId,
                    u.UserName ?? string.Empty,
                    filteredPredictions
                        .Where(p => p.UserId == pm.UserId && p.Points != null)
                        .Sum(p => (int?)p.Points) ?? 0,
                    filteredPredictions
                        .Count(p => p.UserId == pm.UserId && p.HitType == PredictionHitType.Exact),
                    filteredPredictions
                        .Count(p => p.UserId == pm.UserId && p.HitType == PredictionHitType.Difference),
                    filteredPredictions
                        .Count(p => p.UserId == pm.UserId)))
            .ToListAsync(cancellationToken);

        var ranked = StandingsCalculator.Rank(rawEntries);

        var rows = ranked
            .Select(r => new PoolStandingRowResponse(
                r.Position,
                r.UserId,
                r.Username,
                r.Points,
                r.ExactCount,
                r.DifferenceCount,
                r.PredictedCount,
                r.UserId == access.CurrentUserId))
            .ToList();

        return Ok(new PoolStandingsResponse(matchdayId, rows));
    }
}
