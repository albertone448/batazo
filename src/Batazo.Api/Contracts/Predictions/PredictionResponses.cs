namespace Batazo.Api.Contracts.Predictions;

public sealed record PoolMatchdayResponse(
    Guid Id,
    int Order,
    string Name,
    bool IsSpecial,
    int MatchCount);

public sealed record MyPredictionResponse(
    int HomeGoals,
    int AwayGoals,
    int? Points,
    string? HitType,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record PoolMatchItemResponse(
    Guid Id,
    Guid MatchdayId,
    string HomeTeamName,
    string HomeTeamCode,
    string HomeTeamColor,
    string AwayTeamName,
    string AwayTeamCode,
    string AwayTeamColor,
    DateTimeOffset KickoffAt,
    string Status,
    int? HomeScore,
    int? AwayScore,
    bool IsOpen,
    bool CanViewOthers,
    MyPredictionResponse? MyPrediction);

public sealed record PoolMatchesResponse(
    IReadOnlyList<PoolMatchdayResponse> Matchdays,
    IReadOnlyList<PoolMatchItemResponse> Matches,
    Guid? DefaultMatchdayId);

public sealed record SavedPredictionItemResponse(
    Guid MatchId,
    int HomeGoals,
    int AwayGoals,
    DateTimeOffset UpdatedAt);

public sealed record SavePredictionsBatchResponse(
    IReadOnlyList<SavedPredictionItemResponse> Saved,
    IReadOnlyList<Guid> ClosedMatchIds);

public sealed record PoolMatchPredictionItemResponse(
    Guid UserId,
    string Username,
    int HomeGoals,
    int AwayGoals,
    int? Points,
    string? HitType,
    bool IsCurrentUser);
