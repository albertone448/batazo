namespace Batazo.Domain.Competitions;

public sealed class CompetitionTeam
{
    private CompetitionTeam()
    {
    }

    internal CompetitionTeam(Guid competitionId, Guid teamId, string teamCode)
    {
        CompetitionId = competitionId;
        TeamId = teamId;
        TeamCode = teamCode;
    }

    public Guid CompetitionId { get; private set; }

    public Guid TeamId { get; private set; }

    // Denormalized copy of Team.Code so PostgreSQL enforces UNIQUE (competition_id, team_code).
    public string TeamCode { get; private set; } = string.Empty;

    public Team Team { get; private set; } = null!;

    public void SyncTeamCode(string code)
    {
        TeamCode = code.Trim().ToUpperInvariant();
    }
}
