namespace Batazo.Api.Contracts.Admin.Competitions;

public sealed record CompetitionSummaryResponse(
    Guid Id,
    string Name,
    string Season,
    string Source,
    bool IsArchived,
    int TeamCount,
    int MatchdayCount,
    int MatchCount);

public sealed record CompetitionTeamResponse(
    Guid TeamId,
    string Name,
    string Code,
    string Color,
    bool HasMatches);

public sealed record CompetitionDetailResponse(
    Guid Id,
    string Name,
    string Season,
    string Source,
    bool IsArchived,
    IReadOnlyList<CompetitionTeamResponse> Teams);
