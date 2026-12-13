using Batazo.Domain.Pools;
using Batazo.Domain.Predictions;

namespace Batazo.Domain.Tests;

public sealed class ScoringCalculatorTests
{
    [Theory]
    // Actual 2-1 against required minimum cases
    [InlineData(2, 1, 2, 1, 5, PredictionHitType.Exact)]
    [InlineData(1, 0, 2, 1, 3, PredictionHitType.Difference)]
    [InlineData(3, 2, 2, 1, 3, PredictionHitType.Difference)]
    [InlineData(3, 0, 2, 1, 1, PredictionHitType.Outcome)]
    [InlineData(1, 1, 2, 1, 0, PredictionHitType.Miss)]
    [InlineData(0, 2, 2, 1, 0, PredictionHitType.Miss)]
    // Draws
    [InlineData(1, 1, 0, 0, 3, PredictionHitType.Difference)]
    [InlineData(2, 2, 0, 0, 3, PredictionHitType.Difference)]
    [InlineData(0, 0, 0, 0, 5, PredictionHitType.Exact)]
    [InlineData(1, 0, 0, 0, 0, PredictionHitType.Miss)]
    // Away wins
    [InlineData(0, 2, 0, 2, 5, PredictionHitType.Exact)]
    [InlineData(1, 3, 0, 2, 3, PredictionHitType.Difference)]
    [InlineData(0, 1, 0, 2, 1, PredictionHitType.Outcome)]
    [InlineData(2, 0, 0, 2, 0, PredictionHitType.Miss)]
    public void Calculate_with_default_5_3_1_rules_returns_expected_points_and_hit_type(
        int predHome,
        int predAway,
        int actualHome,
        int actualAway,
        int expectedPoints,
        PredictionHitType expectedHitType)
    {
        var result = ScoringCalculator.Calculate(
            predHome,
            predAway,
            actualHome,
            actualAway,
            ScoringRules.Default);

        Assert.Equal(expectedPoints, result.Points);
        Assert.Equal(expectedHitType, result.HitType);
    }

    [Fact]
    public void Calculate_respects_custom_scoring_rules()
    {
        var custom = ScoringRules.Create(exactPoints: 10, differencePoints: 6, outcomePoints: 2).Value;

        Assert.Equal(new ScoringResult(10, PredictionHitType.Exact), ScoringCalculator.Calculate(2, 1, 2, 1, custom));
        Assert.Equal(new ScoringResult(6, PredictionHitType.Difference), ScoringCalculator.Calculate(1, 0, 2, 1, custom));
        Assert.Equal(new ScoringResult(6, PredictionHitType.Difference), ScoringCalculator.Calculate(1, 1, 0, 0, custom));
        Assert.Equal(new ScoringResult(2, PredictionHitType.Outcome), ScoringCalculator.Calculate(3, 0, 2, 1, custom));
        Assert.Equal(new ScoringResult(0, PredictionHitType.Miss), ScoringCalculator.Calculate(0, 1, 2, 1, custom));
    }
}
