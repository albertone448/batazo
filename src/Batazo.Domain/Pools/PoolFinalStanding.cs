namespace Batazo.Domain.Pools;

public sealed class PoolFinalStanding
{
    private PoolFinalStanding()
    {
    }

    public PoolFinalStanding(
        Guid poolId,
        Guid userId,
        int position,
        string username,
        int points,
        int exactCount,
        int differenceCount,
        int predictedCount)
    {
        PoolId = poolId;
        UserId = userId;
        Position = position;
        Username = username;
        Points = points;
        ExactCount = exactCount;
        DifferenceCount = differenceCount;
        PredictedCount = predictedCount;
    }

    public Guid PoolId { get; private set; }

    public Guid UserId { get; private set; }

    public int Position { get; private set; }

    public string Username { get; private set; } = string.Empty;

    public int Points { get; private set; }

    public int ExactCount { get; private set; }

    public int DifferenceCount { get; private set; }

    public int PredictedCount { get; private set; }
}
