namespace Batazo.Domain.Pools;

public sealed record StandingEntryInput(
    Guid UserId,
    string Username,
    int Points,
    int ExactCount,
    int DifferenceCount,
    int PredictedCount);

public sealed record StandingRow(
    int Position,
    Guid UserId,
    string Username,
    int Points,
    int ExactCount,
    int DifferenceCount,
    int PredictedCount);

public static class StandingsCalculator
{
    /// <summary>
    /// Orders pool members by points, exact hits, difference hits, and username,
    /// assigning shared positions with standard competition gaps (1, 1, 3).
    /// </summary>
    public static IReadOnlyList<StandingRow> Rank(IReadOnlyCollection<StandingEntryInput> entries)
    {
        if (entries.Count == 0)
        {
            return [];
        }

        var ordered = entries
            .OrderByDescending(e => e.Points)
            .ThenByDescending(e => e.ExactCount)
            .ThenByDescending(e => e.DifferenceCount)
            .ThenBy(e => e.Username, StringComparer.OrdinalIgnoreCase)
            .ThenBy(e => e.Username, StringComparer.Ordinal)
            .ThenBy(e => e.UserId)
            .ToList();

        var result = new List<StandingRow>(ordered.Count);
        var currentPosition = 1;

        for (var i = 0; i < ordered.Count; i++)
        {
            var item = ordered[i];
            if (i > 0)
            {
                var prev = ordered[i - 1];
                var isTied = item.Points == prev.Points
                    && item.ExactCount == prev.ExactCount
                    && item.DifferenceCount == prev.DifferenceCount;

                if (!isTied)
                {
                    currentPosition = i + 1;
                }
            }

            result.Add(new StandingRow(
                currentPosition,
                item.UserId,
                item.Username,
                item.Points,
                item.ExactCount,
                item.DifferenceCount,
                item.PredictedCount));
        }

        return result;
    }
}
