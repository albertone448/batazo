using Batazo.Domain.Common;

namespace Batazo.Domain.Competitions;

public sealed class Match
{
    private Match()
    {
    }

    public Guid Id { get; private set; }

    public Guid CompetitionId { get; private set; }

    public Guid MatchdayId { get; private set; }

    public Guid HomeTeamId { get; private set; }

    public Guid AwayTeamId { get; private set; }

    public DateTimeOffset KickoffAt { get; private set; }

    public MatchStatus Status { get; private set; }

    // Once a match starts, it never reopens for predictions or team edits even if rescheduled.
    public bool HasStarted { get; private set; }

    public int? HomeScore { get; private set; }

    public int? AwayScore { get; private set; }

    public bool IsManualOverride { get; private set; }

    public string? ExternalProvider { get; private set; }

    public string? ExternalId { get; private set; }

    // Mapped to PostgreSQL xmin system column for optimistic concurrency.
    public uint Version { get; private set; }

    public static Result<Match> Create(
        Guid competitionId,
        Guid matchdayId,
        Guid homeTeamId,
        Guid awayTeamId,
        DateTimeOffset kickoffAt,
        string? externalProvider = null,
        string? externalId = null)
    {
        if (homeTeamId == awayTeamId)
        {
            return Result.Failure<Match>(CompetitionErrors.MatchSameTeam);
        }

        return Result.Success(new Match
        {
            Id = Guid.NewGuid(),
            CompetitionId = competitionId,
            MatchdayId = matchdayId,
            HomeTeamId = homeTeamId,
            AwayTeamId = awayTeamId,
            KickoffAt = kickoffAt.ToUniversalTime(),
            Status = MatchStatus.Scheduled,
            HasStarted = false,
            HomeScore = null,
            AwayScore = null,
            IsManualOverride = false,
            ExternalProvider = string.IsNullOrWhiteSpace(externalProvider) ? null : externalProvider.Trim(),
            ExternalId = string.IsNullOrWhiteSpace(externalId) ? null : externalId.Trim(),
        });
    }

    public bool CanEditTeamsOrDelete(DateTimeOffset now) =>
        !HasStarted && Status == MatchStatus.Scheduled && now < KickoffAt;

    public Result UpdateBeforeStart(
        Guid matchdayId,
        Guid homeTeamId,
        Guid awayTeamId,
        DateTimeOffset kickoffAt,
        DateTimeOffset now)
    {
        if (!CanEditTeamsOrDelete(now))
        {
            return Result.Failure(CompetitionErrors.MatchAlreadyStarted);
        }

        if (homeTeamId == awayTeamId)
        {
            return Result.Failure(CompetitionErrors.MatchSameTeam);
        }

        MatchdayId = matchdayId;
        HomeTeamId = homeTeamId;
        AwayTeamId = awayTeamId;
        KickoffAt = kickoffAt.ToUniversalTime();
        return Result.Success();
    }

    public Result EnsureCanDelete(DateTimeOffset now) =>
        CanEditTeamsOrDelete(now)
            ? Result.Success()
            : Result.Failure(CompetitionErrors.MatchAlreadyStarted);

    public Result Reschedule(DateTimeOffset newKickoffAt)
    {
        if (Status is MatchStatus.Finished or MatchStatus.Cancelled)
        {
            return Result.Failure(CompetitionErrors.MatchCannotReschedule);
        }

        KickoffAt = newKickoffAt.ToUniversalTime();
        return Result.Success();
    }

    public Result Start()
    {
        if (Status is not (MatchStatus.Scheduled or MatchStatus.Suspended))
        {
            return Result.Failure(CompetitionErrors.MatchInvalidTransition);
        }

        Status = MatchStatus.InPlay;
        HasStarted = true;
        return Result.Success();
    }

    public Result Suspend()
    {
        if (Status is not (MatchStatus.Scheduled or MatchStatus.InPlay))
        {
            return Result.Failure(CompetitionErrors.MatchInvalidTransition);
        }

        if (Status == MatchStatus.InPlay)
        {
            HasStarted = true;
        }

        Status = MatchStatus.Suspended;
        return Result.Success();
    }

    public Result Cancel()
    {
        if (Status is MatchStatus.Finished or MatchStatus.Cancelled)
        {
            return Result.Failure(CompetitionErrors.MatchInvalidTransition);
        }

        Status = MatchStatus.Cancelled;
        HomeScore = null;
        AwayScore = null;
        return Result.Success();
    }

    public Result Finish(int homeScore, int awayScore, bool isManualOverride = false)
    {
        if (Status is not (MatchStatus.Scheduled or MatchStatus.InPlay or MatchStatus.Suspended))
        {
            return Result.Failure(CompetitionErrors.MatchInvalidTransition);
        }

        if (homeScore < 0 || awayScore < 0)
        {
            return Result.Failure(CompetitionErrors.MatchScoreNegative);
        }

        Status = MatchStatus.Finished;
        HasStarted = true;
        HomeScore = homeScore;
        AwayScore = awayScore;
        if (isManualOverride)
        {
            IsManualOverride = true;
        }

        return Result.Success();
    }

    public Result CorrectScore(int homeScore, int awayScore, bool isManualOverride = false)
    {
        if (Status != MatchStatus.Finished)
        {
            return Result.Failure(CompetitionErrors.MatchNotFinished);
        }

        if (homeScore < 0 || awayScore < 0)
        {
            return Result.Failure(CompetitionErrors.MatchScoreNegative);
        }

        HomeScore = homeScore;
        AwayScore = awayScore;
        if (isManualOverride)
        {
            IsManualOverride = true;
        }

        return Result.Success();
    }

    public void ClearManualOverride() => IsManualOverride = false;
}
