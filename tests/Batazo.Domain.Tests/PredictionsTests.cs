using Batazo.Domain.Competitions;
using Batazo.Domain.Predictions;

namespace Batazo.Domain.Tests;

public sealed class PredictionsTests
{
    private static readonly DateTimeOffset Kickoff = new(2026, 12, 20, 19, 0, 0, TimeSpan.Zero);

    private static Match CreateScheduledMatch(DateTimeOffset? kickoff = null) =>
        Match.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            kickoff ?? Kickoff).Value;

    [Fact]
    public void Prediction_is_open_one_second_before_kickoff_and_closed_at_and_after_kickoff()
    {
        var match = CreateScheduledMatch();

        Assert.True(PredictionRules.IsOpen(match, Kickoff.AddSeconds(-1)));
        Assert.False(PredictionRules.IsOpen(match, Kickoff));
        Assert.False(PredictionRules.IsOpen(match, Kickoff.AddSeconds(1)));

        var before = Prediction.Create(Guid.NewGuid(), match, Guid.NewGuid(), 2, 1, Kickoff.AddSeconds(-1));
        Assert.True(before.IsSuccess);

        var atKickoff = Prediction.Create(Guid.NewGuid(), match, Guid.NewGuid(), 2, 1, Kickoff);
        Assert.True(atKickoff.IsFailure);
        Assert.Equal(PredictionErrors.MatchClosed, atKickoff.Error);

        var after = Prediction.Create(Guid.NewGuid(), match, Guid.NewGuid(), 2, 1, Kickoff.AddSeconds(1));
        Assert.True(after.IsFailure);
        Assert.Equal(PredictionErrors.MatchClosed, after.Error);
    }

    [Fact]
    public void Match_rescheduled_before_starting_stays_open_until_new_kickoff()
    {
        var match = CreateScheduledMatch();
        var newKickoff = Kickoff.AddDays(2);
        Assert.True(match.Reschedule(newKickoff).IsSuccess);

        Assert.True(PredictionRules.IsOpen(match, Kickoff.AddHours(1)));
        Assert.True(PredictionRules.IsOpen(match, newKickoff.AddSeconds(-1)));
        Assert.False(PredictionRules.IsOpen(match, newKickoff));
    }

    [Fact]
    public void Match_rescheduled_after_starting_stays_closed_forever()
    {
        var match = CreateScheduledMatch();
        Assert.True(match.Start().IsSuccess);
        Assert.True(match.Suspend().IsSuccess);
        Assert.True(match.Reschedule(Kickoff.AddDays(3)).IsSuccess);

        Assert.False(PredictionRules.IsOpen(match, Kickoff.AddHours(-1)));
        Assert.False(PredictionRules.IsOpen(match, Kickoff.AddDays(1)));
    }

    [Fact]
    public void Non_scheduled_statuses_are_always_closed()
    {
        var inPlay = CreateScheduledMatch();
        inPlay.Start();
        Assert.False(PredictionRules.IsOpen(inPlay, Kickoff.AddHours(-1)));

        var suspended = CreateScheduledMatch();
        suspended.Suspend();
        Assert.False(PredictionRules.IsOpen(suspended, Kickoff.AddHours(-1)));

        var cancelled = CreateScheduledMatch();
        cancelled.Cancel();
        Assert.False(PredictionRules.IsOpen(cancelled, Kickoff.AddHours(-1)));

        var finished = CreateScheduledMatch();
        finished.Finish(1, 0);
        Assert.False(PredictionRules.IsOpen(finished, Kickoff.AddHours(-1)));
    }

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(20, 20, true)]
    [InlineData(-1, 0, false)]
    [InlineData(0, -1, false)]
    [InlineData(21, 0, false)]
    [InlineData(0, 21, false)]
    public void Prediction_validates_goal_range_0_to_20(int home, int away, bool expectedSuccess)
    {
        var match = CreateScheduledMatch();
        var result = Prediction.Create(Guid.NewGuid(), match, Guid.NewGuid(), home, away, Kickoff.AddHours(-1));

        Assert.Equal(expectedSuccess, result.IsSuccess);
        if (!expectedSuccess)
        {
            Assert.Equal(PredictionErrors.InvalidGoals, result.Error);
        }
    }

    [Fact]
    public void Others_predictions_are_only_visible_for_finished_matches()
    {
        var scheduled = CreateScheduledMatch();
        Assert.False(PredictionRules.CanViewOthersPredictions(scheduled));

        var inPlay = CreateScheduledMatch();
        inPlay.Start();
        Assert.False(PredictionRules.CanViewOthersPredictions(inPlay));

        var suspended = CreateScheduledMatch();
        suspended.Suspend();
        Assert.False(PredictionRules.CanViewOthersPredictions(suspended));

        var cancelled = CreateScheduledMatch();
        cancelled.Cancel();
        Assert.False(PredictionRules.CanViewOthersPredictions(cancelled));

        var finished = CreateScheduledMatch();
        finished.Finish(2, 1);
        Assert.True(PredictionRules.CanViewOthersPredictions(finished));
    }
}
