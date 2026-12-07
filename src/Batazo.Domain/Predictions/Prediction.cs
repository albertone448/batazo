using Batazo.Domain.Common;
using Batazo.Domain.Competitions;

namespace Batazo.Domain.Predictions;

public sealed class Prediction
{
    private Prediction()
    {
    }

    public Guid Id { get; private set; }

    public Guid PoolId { get; private set; }

    public Guid MatchId { get; private set; }

    public Guid UserId { get; private set; }

    public int HomeGoals { get; private set; }

    public int AwayGoals { get; private set; }

    public int? Points { get; private set; }

    public PredictionHitType? HitType { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static Result<Prediction> Create(
        Guid poolId,
        Match match,
        Guid userId,
        int homeGoals,
        int awayGoals,
        DateTimeOffset now)
    {
        if (!PredictionRules.IsOpen(match, now))
        {
            return Result.Failure<Prediction>(PredictionErrors.MatchClosed);
        }

        if (!AreGoalsValid(homeGoals, awayGoals))
        {
            return Result.Failure<Prediction>(PredictionErrors.InvalidGoals);
        }

        var utcNow = now.ToUniversalTime();
        return Result.Success(new Prediction
        {
            Id = Guid.NewGuid(),
            PoolId = poolId,
            MatchId = match.Id,
            UserId = userId,
            HomeGoals = homeGoals,
            AwayGoals = awayGoals,
            Points = null,
            HitType = null,
            CreatedAt = utcNow,
            UpdatedAt = utcNow,
        });
    }

    public Result Update(Match match, int homeGoals, int awayGoals, DateTimeOffset now)
    {
        if (!PredictionRules.IsOpen(match, now))
        {
            return Result.Failure(PredictionErrors.MatchClosed);
        }

        if (!AreGoalsValid(homeGoals, awayGoals))
        {
            return Result.Failure(PredictionErrors.InvalidGoals);
        }

        HomeGoals = homeGoals;
        AwayGoals = awayGoals;
        UpdatedAt = now.ToUniversalTime();
        return Result.Success();
    }

    public void ApplyScore(int points, PredictionHitType hitType)
    {
        Points = points;
        HitType = hitType;
    }

    public void ClearScore()
    {
        Points = null;
        HitType = null;
    }

    private static bool AreGoalsValid(int homeGoals, int awayGoals) =>
        homeGoals is >= PredictionRules.MinGoals and <= PredictionRules.MaxGoals
        && awayGoals is >= PredictionRules.MinGoals and <= PredictionRules.MaxGoals;
}
