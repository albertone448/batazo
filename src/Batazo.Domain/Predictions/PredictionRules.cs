using Batazo.Domain.Competitions;

namespace Batazo.Domain.Predictions;

public enum PredictionHitType
{
    Miss = 0,
    Outcome = 1,
    Difference = 2,
    Exact = 3,
}

public static class PredictionRules
{
    public const int MinGoals = 0;
    public const int MaxGoals = 20;

    public static bool IsOpen(Match match, DateTimeOffset now) =>
        !match.HasStarted
        && match.Status == MatchStatus.Scheduled
        && now < match.KickoffAt;

    public static bool CanViewOthersPredictions(Match match) =>
        match.Status == MatchStatus.Finished;
}
