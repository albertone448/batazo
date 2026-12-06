namespace Batazo.Api.Contracts.Admin.Teams;

public sealed record TeamResponse(
    Guid Id,
    string Name,
    string Code,
    string Color,
    bool IsArchived,
    bool HasMatches);

public sealed record DeleteTeamResponse(bool Archived);
