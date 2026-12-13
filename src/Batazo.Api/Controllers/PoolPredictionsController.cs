using System.Diagnostics;
using Batazo.Api.Contracts.Predictions;
using Batazo.Api.Errors;
using Batazo.Api.Security;
using Batazo.Domain.Competitions;
using Batazo.Domain.Pools;
using Batazo.Domain.Predictions;
using Batazo.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Batazo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/pools/{poolId:guid}")]
public sealed class PoolPredictionsController(
    BatazoDbContext db,
    TimeProvider timeProvider) : ControllerBase
{
    [HttpGet("matches")]
    public async Task<ActionResult<PoolMatchesResponse>> ListMatches(
        Guid poolId,
        CancellationToken cancellationToken)
    {
        var access = HttpContext.GetPoolAccess();
        var now = timeProvider.GetUtcNow();

        var teams = await (
                from ct in db.CompetitionTeams.AsNoTracking()
                join t in db.Teams.AsNoTracking() on ct.TeamId equals t.Id
                where ct.CompetitionId == access.CompetitionId
                select new { t.Id, t.Name, Code = ct.TeamCode, t.Color })
            .ToDictionaryAsync(t => t.Id, cancellationToken);

        var rawMatchdays = await db.Matchdays
            .AsNoTracking()
            .Where(md => md.CompetitionId == access.CompetitionId)
            .OrderBy(md => md.Order)
            .ToListAsync(cancellationToken);

        var rawMatches = await db.Matches
            .AsNoTracking()
            .Where(m => m.CompetitionId == access.CompetitionId)
            .OrderBy(m => m.KickoffAt)
            .ThenBy(m => m.Id)
            .ToListAsync(cancellationToken);

        var myPredictions = await db.Predictions
            .AsNoTracking()
            .Where(p => p.PoolId == poolId && p.UserId == access.CurrentUserId)
            .ToDictionaryAsync(p => p.MatchId, cancellationToken);

        var countsByMatchday = rawMatches
            .GroupBy(m => m.MatchdayId)
            .ToDictionary(g => g.Key, g => g.Count());

        var matchdays = rawMatchdays
            .Select(md => new PoolMatchdayResponse(
                md.Id,
                md.Order,
                md.Name,
                md.IsSpecial,
                countsByMatchday.GetValueOrDefault(md.Id)))
            .ToList();

        var matches = rawMatches
            .Select(m =>
            {
                teams.TryGetValue(m.HomeTeamId, out var home);
                teams.TryGetValue(m.AwayTeamId, out var away);
                myPredictions.TryGetValue(m.Id, out var pred);

                return new PoolMatchItemResponse(
                    m.Id,
                    m.MatchdayId,
                    home?.Name ?? string.Empty,
                    home?.Code ?? string.Empty,
                    home?.Color ?? "#0C2256",
                    away?.Name ?? string.Empty,
                    away?.Code ?? string.Empty,
                    away?.Color ?? "#0C2256",
                    m.KickoffAt,
                    m.Status.ToString(),
                    m.HomeScore,
                    m.AwayScore,
                    PredictionRules.IsOpen(m, now),
                    PredictionRules.CanViewOthersPredictions(m),
                    pred is null
                        ? null
                        : new MyPredictionResponse(
                            pred.HomeGoals,
                            pred.AwayGoals,
                            pred.Points,
                            pred.HitType?.ToString(),
                            pred.CreatedAt,
                            pred.UpdatedAt));
            })
            .ToList();

        var defaultMatchdayId = MatchdaySelector.SelectDefaultMatchdayId(
            rawMatchdays.Select(md => new MatchdaySummary(md.Id, md.Order)).ToList(),
            rawMatches.Select(m => new MatchScheduleItem(m.MatchdayId, m.KickoffAt, m.Status)).ToList(),
            now);

        return Ok(new PoolMatchesResponse(matchdays, matches, defaultMatchdayId));
    }

    [HttpPut("predictions")]
    public async Task<IActionResult> SaveBatch(
        Guid poolId,
        SavePredictionsBatchRequest request,
        CancellationToken cancellationToken)
    {
        var access = HttpContext.GetPoolAccess();
        var isFinalized = await db.Pools
            .AsNoTracking()
            .Where(p => p.Id == poolId)
            .Select(p => p.FinalizedAt != null)
            .SingleOrDefaultAsync(cancellationToken);

        if (isFinalized)
        {
            return PoolErrors.PoolFinalized.ToProblemResult(HttpContext);
        }

        var itemsByMatch = new Dictionary<Guid, PredictionInputItem>();
        foreach (var item in request.Items)
        {
            itemsByMatch[item.MatchId] = item;
        }

        var matchIds = itemsByMatch.Keys.ToList();
        var matchesById = await db.Matches
            .AsNoTracking()
            .Where(m => m.CompetitionId == access.CompetitionId && matchIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, cancellationToken);

        if (matchesById.Count != matchIds.Count)
        {
            return PredictionErrors.MatchNotInCompetition.ToProblemResult(HttpContext);
        }

        for (var attempt = 0; attempt < 2; attempt++)
        {
            var now = timeProvider.GetUtcNow();
            var existing = await db.Predictions
                .Where(p => p.PoolId == poolId
                    && p.UserId == access.CurrentUserId
                    && matchIds.Contains(p.MatchId))
                .ToDictionaryAsync(p => p.MatchId, cancellationToken);

            var closedMatchIds = new List<Guid>();
            var savedEntities = new List<Prediction>();

            foreach (var item in itemsByMatch.Values)
            {
                var match = matchesById[item.MatchId];
                if (!PredictionRules.IsOpen(match, now))
                {
                    closedMatchIds.Add(match.Id);
                    continue;
                }

                if (existing.TryGetValue(match.Id, out var current))
                {
                    var updated = current.Update(match, item.HomeGoals, item.AwayGoals, now);
                    if (updated.IsFailure)
                    {
                        return updated.Error!.ToProblemResult(HttpContext);
                    }

                    savedEntities.Add(current);
                }
                else
                {
                    var created = Prediction.Create(
                        poolId,
                        match,
                        access.CurrentUserId,
                        item.HomeGoals,
                        item.AwayGoals,
                        now);

                    if (created.IsFailure)
                    {
                        return created.Error!.ToProblemResult(HttpContext);
                    }

                    db.Predictions.Add(created.Value);
                    savedEntities.Add(created.Value);
                }
            }

            if (savedEntities.Count == 0 && closedMatchIds.Count > 0)
            {
                var problem = new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Conflict",
                    Detail = PredictionErrors.MatchClosed.Message,
                };
                problem.Extensions["code"] = PredictionErrors.MatchClosed.Code;
                problem.Extensions["closedMatchIds"] = closedMatchIds;
                problem.Extensions["traceId"] = Activity.Current?.Id ?? HttpContext.TraceIdentifier;

                return new ObjectResult(problem)
                {
                    StatusCode = StatusCodes.Status409Conflict,
                    ContentTypes = { "application/problem+json" },
                };
            }

            try
            {
                await db.SaveChangesAsync(cancellationToken);

                var savedResponse = savedEntities
                    .Select(p => new SavedPredictionItemResponse(p.MatchId, p.HomeGoals, p.AwayGoals, p.UpdatedAt))
                    .ToList();

                return Ok(new SavePredictionsBatchResponse(savedResponse, closedMatchIds));
            }
            catch (DbUpdateException ex) when (attempt == 0 && PostgresErrorHelper.IsUniqueViolation(ex))
            {
                // Concurrent first-time submit for the same (user, pool, match); retry as update.
                db.ChangeTracker.Clear();
            }
        }

        return PredictionErrors.MatchClosed.ToProblemResult(HttpContext);
    }

    [HttpGet("matches/{matchId:guid}/predictions")]
    public async Task<IActionResult> ListMatchPredictions(
        Guid poolId,
        Guid matchId,
        CancellationToken cancellationToken)
    {
        var access = HttpContext.GetPoolAccess();

        var match = await db.Matches
            .AsNoTracking()
            .SingleOrDefaultAsync(
                m => m.Id == matchId && m.CompetitionId == access.CompetitionId,
                cancellationToken);

        if (match is null)
        {
            return PredictionErrors.MatchNotInCompetition.ToProblemResult(HttpContext);
        }

        if (!PredictionRules.CanViewOthersPredictions(match))
        {
            return PredictionErrors.OthersNotVisibleYet.ToProblemResult(HttpContext);
        }

        var items = await (
                from p in db.Predictions.AsNoTracking()
                join u in db.Users.AsNoTracking() on p.UserId equals u.Id
                where p.PoolId == poolId && p.MatchId == matchId
                orderby p.Points descending, u.UserName
                select new PoolMatchPredictionItemResponse(
                    p.UserId,
                    u.UserName ?? string.Empty,
                    p.HomeGoals,
                    p.AwayGoals,
                    p.Points,
                    p.HitType != null ? p.HitType.Value.ToString() : null,
                    p.UserId == access.CurrentUserId))
            .ToListAsync(cancellationToken);

        return Ok(items);
    }
}
