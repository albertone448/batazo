namespace Batazo.Api.Contracts.Admin.Matches;

public sealed record AdminCompetitionInfoResponse(
    Guid Id,
    string Name,
    string Season,
    string Source,
    bool IsArchived);

public sealed record AdminCompetitionTeamOptionResponse(
    Guid Id,
    string Name,
    string Code,
    string Color);

public sealed record AdminMatchdayResponse(
    Guid Id,
    int Order,
    int? Number,
    string Name,
    bool IsSpecial,
    int MatchCount);

public sealed record AdminMatchResponse(
    Guid Id,
    Guid CompetitionId,
    Guid MatchdayId,
    Guid HomeTeamId,
    string HomeTeamName,
    string HomeTeamCode,
    string HomeTeamColor,
    Guid AwayTeamId,
    string AwayTeamName,
    string AwayTeamCode,
    string AwayTeamColor,
    DateTimeOffset KickoffAt,
    string Status,
    bool HasStarted,
    int? HomeScore,
    int? AwayScore,
    bool CanEditOrDelete,
    int PredictionCount,
    uint Version);

public sealed record AdminCompetitionMatchesResponse(
    AdminCompetitionInfoResponse Competition,
    IReadOnlyList<AdminCompetitionTeamOptionResponse> Teams,
    IReadOnlyList<AdminMatchdayResponse> Matchdays,
    IReadOnlyList<AdminMatchResponse> Matches,
    Guid? DefaultMatchdayId);
