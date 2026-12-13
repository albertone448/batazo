using Batazo.Domain.Competitions;
using Batazo.Domain.Predictions;
using Batazo.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Batazo.Infrastructure.Scoring;

public sealed class MatchScoringService(BatazoDbContext db)
{
    /// <summary>
    /// Recalculates points and hit types from scratch for every prediction on <paramref name="match"/>
    /// across all pools, respecting each pool's <see cref="Domain.Pools.ScoringRules"/>.
    /// Does not call SaveChangesAsync so the caller can commit match update, audit log and scores
    /// inside one PostgreSQL transaction.
    /// </summary>
    public async Task<int> RecalculateMatchAsync(Match match, CancellationToken cancellationToken)
    {
        var predictions = await db.Predictions
            .Where(p => p.MatchId == match.Id)
            .ToListAsync(cancellationToken);

        if (predictions.Count == 0)
        {
            return 0;
        }

        if (match.Status != MatchStatus.Finished
            || !match.HomeScore.HasValue
            || !match.AwayScore.HasValue)
        {
            foreach (var prediction in predictions)
            {
                prediction.ClearScore();
            }

            return predictions.Count;
        }

        var poolIds = predictions.Select(p => p.PoolId).Distinct().ToList();
        var rulesByPool = await db.Pools
            .AsNoTracking()
            .Where(p => poolIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.ScoringRules, cancellationToken);

        var actualHome = match.HomeScore.Value;
        var actualAway = match.AwayScore.Value;

        foreach (var prediction in predictions)
        {
            if (!rulesByPool.TryGetValue(prediction.PoolId, out var rules))
            {
                prediction.ClearScore();
                continue;
            }

            var scored = ScoringCalculator.Calculate(
                prediction.HomeGoals,
                prediction.AwayGoals,
                actualHome,
                actualAway,
                rules);

            prediction.ApplyScore(scored.Points, scored.HitType);
        }

        return predictions.Count;
    }
}
