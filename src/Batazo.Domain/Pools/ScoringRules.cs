using Batazo.Domain.Common;

namespace Batazo.Domain.Pools;

public sealed record ScoringRules
{
    public const int DefaultExactPoints = 5;
    public const int DefaultDifferencePoints = 3;
    public const int DefaultOutcomePoints = 1;

    private ScoringRules()
    {
    }

    private ScoringRules(int exactPoints, int differencePoints, int outcomePoints)
    {
        ExactPoints = exactPoints;
        DifferencePoints = differencePoints;
        OutcomePoints = outcomePoints;
    }

    public int ExactPoints { get; private set; }

    public int DifferencePoints { get; private set; }

    public int OutcomePoints { get; private set; }

    public static ScoringRules Default => new(
        DefaultExactPoints,
        DefaultDifferencePoints,
        DefaultOutcomePoints);

    public static Result<ScoringRules> Create(int exactPoints, int differencePoints, int outcomePoints)
    {
        if (outcomePoints < 0 || differencePoints < outcomePoints || exactPoints < differencePoints)
        {
            return Result.Failure<ScoringRules>(PoolErrors.ScoringRulesInvalid);
        }

        return Result.Success(new ScoringRules(exactPoints, differencePoints, outcomePoints));
    }
}
