namespace Batazo.Domain.Competitions;

public sealed record MatchdaySummary(Guid Id, int Order);

public sealed record MatchScheduleItem(Guid MatchdayId, DateTimeOffset KickoffAt, MatchStatus Status);

public static class MatchdaySelector
{
    /// <summary>
    /// Selects the matchday of the next upcoming or currently in-play match
    /// (excluding suspended and cancelled matches), or the last matchday if none remain.
    /// </summary>
    public static Guid? SelectDefaultMatchdayId(
        IReadOnlyCollection<MatchdaySummary> matchdays,
        IReadOnlyCollection<MatchScheduleItem> matches,
        DateTimeOffset now)
    {
        if (matchdays.Count == 0)
        {
            return null;
        }

        var orderedMatchdays = matchdays.OrderBy(m => m.Order).ToList();
        var orderById = orderedMatchdays.ToDictionary(m => m.Id, m => m.Order);

        var nextActiveMatch = matches
            .Where(m => orderById.ContainsKey(m.MatchdayId))
            .Where(m => m.Status == MatchStatus.InPlay
                || (m.Status == MatchStatus.Scheduled && m.KickoffAt >= now))
            .OrderBy(m => m.KickoffAt)
            .ThenBy(m => orderById[m.MatchdayId])
            .FirstOrDefault();

        if (nextActiveMatch is not null)
        {
            return nextActiveMatch.MatchdayId;
        }

        // If a scheduled match is already past kickoff without being started yet,
        // still prefer it over jumping to an empty future matchday.
        var overdueScheduled = matches
            .Where(m => orderById.ContainsKey(m.MatchdayId) && m.Status == MatchStatus.Scheduled)
            .OrderBy(m => m.KickoffAt)
            .ThenBy(m => orderById[m.MatchdayId])
            .FirstOrDefault();

        return overdueScheduled?.MatchdayId ?? orderedMatchdays[^1].Id;
    }
}
