using Batazo.Domain.Competitions;

namespace Batazo.Domain.Tests.Competitions;

public sealed class MatchdaySelectorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Returns_null_when_no_matchdays_exist()
    {
        var result = MatchdaySelector.SelectDefaultMatchdayId([], [], Now);
        Assert.Null(result);
    }

    [Fact]
    public void Picks_matchday_of_next_scheduled_or_in_play_match_ignoring_suspended_and_cancelled()
    {
        var md1 = new MatchdaySummary(Guid.NewGuid(), 1);
        var md2 = new MatchdaySummary(Guid.NewGuid(), 2);
        var md3 = new MatchdaySummary(Guid.NewGuid(), 3);

        var matches = new[]
        {
            new MatchScheduleItem(md1.Id, Now.AddDays(-2), MatchStatus.Finished),
            new MatchScheduleItem(md1.Id, Now.AddHours(1), MatchStatus.Suspended),
            new MatchScheduleItem(md1.Id, Now.AddHours(1), MatchStatus.Cancelled),
            new MatchScheduleItem(md2.Id, Now.AddHours(3), MatchStatus.Scheduled),
            new MatchScheduleItem(md3.Id, Now.AddDays(5), MatchStatus.Scheduled),
        };

        var selected = MatchdaySelector.SelectDefaultMatchdayId([md1, md2, md3], matches, Now);

        Assert.Equal(md2.Id, selected);
    }

    [Fact]
    public void Falls_back_to_last_matchday_when_all_matches_are_finished_suspended_or_cancelled()
    {
        var md1 = new MatchdaySummary(Guid.NewGuid(), 1);
        var md2 = new MatchdaySummary(Guid.NewGuid(), 2);

        var matches = new[]
        {
            new MatchScheduleItem(md1.Id, Now.AddDays(-5), MatchStatus.Finished),
            new MatchScheduleItem(md2.Id, Now.AddDays(-1), MatchStatus.Cancelled),
        };

        var selected = MatchdaySelector.SelectDefaultMatchdayId([md1, md2], matches, Now);

        Assert.Equal(md2.Id, selected);
    }
}
