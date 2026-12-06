using Batazo.Domain.Competitions;

namespace Batazo.Domain.Tests.Competitions;

public sealed class MatchTests
{
    private static readonly Guid CompetitionId = Guid.NewGuid();
    private static readonly Guid MatchdayId = Guid.NewGuid();
    private static readonly Guid HomeId = Guid.NewGuid();
    private static readonly Guid AwayId = Guid.NewGuid();
    private static readonly DateTimeOffset Kickoff = new(2026, 12, 10, 20, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_rejects_same_home_and_away_team()
    {
        var result = Match.Create(CompetitionId, MatchdayId, HomeId, HomeId, Kickoff);

        Assert.True(result.IsFailure);
        Assert.Equal(CompetitionErrors.MatchSameTeam.Code, result.Error!.Code);
    }

    [Fact]
    public void UpdateBeforeStart_and_delete_are_allowed_strictly_before_kickoff()
    {
        var match = Match.Create(CompetitionId, MatchdayId, HomeId, AwayId, Kickoff).Value;
        var oneSecondBefore = Kickoff.AddSeconds(-1);
        var newAway = Guid.NewGuid();

        Assert.True(match.CanEditTeamsOrDelete(oneSecondBefore));
        Assert.True(match.UpdateBeforeStart(MatchdayId, HomeId, newAway, Kickoff.AddHours(2), oneSecondBefore).IsSuccess);
        Assert.Equal(newAway, match.AwayTeamId);
        Assert.True(match.EnsureCanDelete(oneSecondBefore).IsSuccess);
    }

    [Fact]
    public void Edit_teams_and_delete_are_blocked_at_kickoff_or_after_start()
    {
        var match = Match.Create(CompetitionId, MatchdayId, HomeId, AwayId, Kickoff).Value;

        Assert.False(match.CanEditTeamsOrDelete(Kickoff));
        Assert.Equal(
            CompetitionErrors.MatchAlreadyStarted.Code,
            match.UpdateBeforeStart(MatchdayId, HomeId, Guid.NewGuid(), Kickoff.AddDays(1), Kickoff).Error!.Code);
        Assert.Equal(
            CompetitionErrors.MatchAlreadyStarted.Code,
            match.EnsureCanDelete(Kickoff).Error!.Code);
    }

    [Fact]
    public void Rescheduling_after_match_started_keeps_hasStarted_true_forever()
    {
        var match = Match.Create(CompetitionId, MatchdayId, HomeId, AwayId, Kickoff).Value;
        Assert.True(match.Start().IsSuccess);
        Assert.True(match.Suspend().IsSuccess);

        var futureKickoff = Kickoff.AddDays(3);
        Assert.True(match.Reschedule(futureKickoff).IsSuccess);

        // Even though kickoff is now in the future, HasStarted stays true so teams cannot be edited.
        Assert.True(match.HasStarted);
        Assert.False(match.CanEditTeamsOrDelete(Kickoff.AddHours(1)));
    }

    [Fact]
    public void Suspended_match_can_resume_and_finish()
    {
        var match = Match.Create(CompetitionId, MatchdayId, HomeId, AwayId, Kickoff).Value;

        Assert.True(match.Start().IsSuccess);
        Assert.True(match.Suspend().IsSuccess);
        Assert.True(match.Start().IsSuccess);
        Assert.True(match.Finish(2, 1).IsSuccess);
        Assert.Equal(MatchStatus.Finished, match.Status);
        Assert.Equal((2, 1), (match.HomeScore, match.AwayScore));
    }

    [Fact]
    public void Cancelled_and_finished_are_final_except_score_correction_on_finished()
    {
        var cancelled = Match.Create(CompetitionId, MatchdayId, HomeId, AwayId, Kickoff).Value;
        Assert.True(cancelled.Cancel().IsSuccess);
        Assert.True(cancelled.Start().IsFailure);
        Assert.True(cancelled.Finish(1, 0).IsFailure);
        Assert.True(cancelled.Reschedule(Kickoff.AddDays(1)).IsFailure);
        Assert.True(cancelled.CorrectScore(1, 0).IsFailure);

        var finished = Match.Create(CompetitionId, MatchdayId, HomeId, AwayId, Kickoff).Value;
        Assert.True(finished.Finish(2, 1).IsSuccess);
        Assert.True(finished.Start().IsFailure);
        Assert.True(finished.Cancel().IsFailure);
        Assert.True(finished.Reschedule(Kickoff.AddDays(1)).IsFailure);

        Assert.True(finished.CorrectScore(3, 1, isManualOverride: true).IsSuccess);
        Assert.Equal((3, 1), (finished.HomeScore, finished.AwayScore));
        Assert.True(finished.IsManualOverride);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    public void Negative_scores_are_rejected(int home, int away)
    {
        var match = Match.Create(CompetitionId, MatchdayId, HomeId, AwayId, Kickoff).Value;

        var finish = match.Finish(home, away);
        Assert.True(finish.IsFailure);
        Assert.Equal(CompetitionErrors.MatchScoreNegative.Code, finish.Error!.Code);
    }
}
