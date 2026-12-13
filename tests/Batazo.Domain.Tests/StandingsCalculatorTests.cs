using Batazo.Domain.Pools;

namespace Batazo.Domain.Tests;

public sealed class StandingsCalculatorTests
{
    [Fact]
    public void Rank_returns_empty_when_no_entries()
    {
        Assert.Empty(StandingsCalculator.Rank([]));
    }

    [Fact]
    public void Rank_orders_by_points_descending()
    {
        var entries = new[]
        {
            new StandingEntryInput(Guid.NewGuid(), "carlos", 5, 1, 0, 2),
            new StandingEntryInput(Guid.NewGuid(), "ana", 12, 2, 0, 3),
            new StandingEntryInput(Guid.NewGuid(), "bruno", 8, 1, 1, 3),
        };

        var rows = StandingsCalculator.Rank(entries);

        Assert.Equal(["ana", "bruno", "carlos"], rows.Select(r => r.Username));
        Assert.Equal([1, 2, 3], rows.Select(r => r.Position));
    }

    [Fact]
    public void Rank_breaks_ties_by_exact_count_then_difference_count()
    {
        var entries = new[]
        {
            new StandingEntryInput(Guid.NewGuid(), "diego", 10, 1, 1, 5),
            new StandingEntryInput(Guid.NewGuid(), "sofia", 10, 2, 0, 2),
            new StandingEntryInput(Guid.NewGuid(), "mateo", 10, 1, 2, 4),
        };

        var rows = StandingsCalculator.Rank(entries);

        Assert.Equal(["sofia", "mateo", "diego"], rows.Select(r => r.Username));
        Assert.Equal([1, 2, 3], rows.Select(r => r.Position));
    }

    [Fact]
    public void Rank_assigns_shared_position_with_gap_when_all_tiebreakers_match()
    {
        var entries = new[]
        {
            new StandingEntryInput(Guid.NewGuid(), "zoe", 10, 1, 1, 4),
            new StandingEntryInput(Guid.NewGuid(), "ana", 10, 1, 1, 3),
            new StandingEntryInput(Guid.NewGuid(), "luis", 6, 0, 2, 4),
            new StandingEntryInput(Guid.NewGuid(), "mario", 0, 0, 0, 0),
        };

        var rows = StandingsCalculator.Rank(entries);

        Assert.Equal(["ana", "zoe", "luis", "mario"], rows.Select(r => r.Username));
        Assert.Equal([1, 1, 3, 4], rows.Select(r => r.Position));
    }

    [Fact]
    public void Rank_includes_zero_point_members_sharing_last_position()
    {
        var entries = new[]
        {
            new StandingEntryInput(Guid.NewGuid(), "b", 0, 0, 0, 0),
            new StandingEntryInput(Guid.NewGuid(), "a", 0, 0, 0, 1),
            new StandingEntryInput(Guid.NewGuid(), "lider", 5, 1, 0, 1),
        };

        var rows = StandingsCalculator.Rank(entries);

        Assert.Equal(["lider", "a", "b"], rows.Select(r => r.Username));
        Assert.Equal([1, 2, 2], rows.Select(r => r.Position));
    }
}
