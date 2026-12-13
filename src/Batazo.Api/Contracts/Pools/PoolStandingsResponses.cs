namespace Batazo.Api.Contracts.Pools;

public sealed record PoolStandingRowResponse(
    int Position,
    Guid UserId,
    string Username,
    int Points,
    int ExactCount,
    int DifferenceCount,
    int PredictedCount,
    bool IsCurrentUser);

public sealed record PoolStandingsResponse(
    Guid? MatchdayId,
    IReadOnlyList<PoolStandingRowResponse> Rows);
