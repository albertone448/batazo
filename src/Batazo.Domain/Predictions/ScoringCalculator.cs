using Batazo.Domain.Pools;

namespace Batazo.Domain.Predictions;

public sealed record ScoringResult(int Points, PredictionHitType HitType);

public static class ScoringCalculator
{
    public static ScoringResult Calculate(
        int predictedHome,
        int predictedAway,
        int actualHome,
        int actualAway,
        ScoringRules rules)
    {
        if (predictedHome == actualHome && predictedAway == actualAway)
        {
            return new ScoringResult(rules.ExactPoints, PredictionHitType.Exact);
        }

        var predictedDiff = predictedHome - predictedAway;
        var actualDiff = actualHome - actualAway;

        // Non-exact draws (e.g. 1-1 vs 0-0) share goal difference 0 -> Difference hit.
        if (predictedDiff == actualDiff)
        {
            return new ScoringResult(rules.DifferencePoints, PredictionHitType.Difference);
        }

        if (Math.Sign(predictedDiff) == Math.Sign(actualDiff))
        {
            return new ScoringResult(rules.OutcomePoints, PredictionHitType.Outcome);
        }

        return new ScoringResult(0, PredictionHitType.Miss);
    }
}
