namespace Batazo.Domain.Competitions;

public enum MatchChangeSource
{
    Manual = 1,
    Sync = 2,
}

public sealed class MatchAuditLog
{
    private MatchAuditLog()
    {
    }

    public Guid Id { get; private set; }

    public Guid MatchId { get; private set; }

    public MatchStatus PreviousStatus { get; private set; }

    public MatchStatus NewStatus { get; private set; }

    public int? PreviousHomeScore { get; private set; }

    public int? PreviousAwayScore { get; private set; }

    public int? NewHomeScore { get; private set; }

    public int? NewAwayScore { get; private set; }

    public DateTimeOffset PreviousKickoffAt { get; private set; }

    public DateTimeOffset NewKickoffAt { get; private set; }

    public MatchChangeSource Source { get; private set; }

    public Guid? PerformedByUserId { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public static MatchAuditLog Record(
        Guid matchId,
        MatchStatus previousStatus,
        MatchStatus newStatus,
        int? previousHomeScore,
        int? previousAwayScore,
        int? newHomeScore,
        int? newAwayScore,
        DateTimeOffset previousKickoffAt,
        DateTimeOffset newKickoffAt,
        MatchChangeSource source,
        Guid? performedByUserId,
        DateTimeOffset occurredAt) => new()
        {
            Id = Guid.NewGuid(),
            MatchId = matchId,
            PreviousStatus = previousStatus,
            NewStatus = newStatus,
            PreviousHomeScore = previousHomeScore,
            PreviousAwayScore = previousAwayScore,
            NewHomeScore = newHomeScore,
            NewAwayScore = newAwayScore,
            PreviousKickoffAt = previousKickoffAt.ToUniversalTime(),
            NewKickoffAt = newKickoffAt.ToUniversalTime(),
            Source = source,
            PerformedByUserId = performedByUserId,
            OccurredAt = occurredAt.ToUniversalTime(),
        };
}
