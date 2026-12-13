using Batazo.Domain.Competitions;

namespace Batazo.Domain.Tests;

public sealed class MatchCsvParserTests
{
    private static readonly Guid SapId = Guid.NewGuid();
    private static readonly Guid AlaId = Guid.NewGuid();
    private static readonly Guid HerId = Guid.NewGuid();

    private static readonly IReadOnlyDictionary<string, Guid> Teams = new Dictionary<string, Guid>
    {
        ["SAP"] = SapId,
        ["ALA"] = AlaId,
        ["HER"] = HerId,
    };

    [Fact]
    public void Parses_valid_csv_with_header_and_applies_utc_offset()
    {
        var csv = """
            local,visitante,fecha
            sap,ala,2026-10-25 19:00
            HER,SAP,2026-10-26T20:30:00Z
            """;

        // Costa Rica UTC-6 (-360 minutes)
        var result = MatchCsvParser.Parse(csv, Teams, utcOffsetMinutes: -360);

        Assert.False(result.HasErrors);
        Assert.Equal(2, result.Rows.Count);
        Assert.Equal(SapId, result.Rows[0].HomeTeamId);
        Assert.Equal(AlaId, result.Rows[0].AwayTeamId);
        Assert.Equal(new DateTimeOffset(2026, 10, 26, 1, 0, 0, TimeSpan.Zero), result.Rows[0].KickoffAtUtc);
        Assert.Equal(new DateTimeOffset(2026, 10, 26, 20, 30, 0, TimeSpan.Zero), result.Rows[1].KickoffAtUtc);
    }

    [Fact]
    public void Reports_row_errors_for_unknown_team_same_team_and_bad_date()
    {
        var csv = """
            SAP,XXX,2026-10-25 19:00
            ALA,ALA,2026-10-25 19:00
            SAP,HER,not-a-date
            SAP,HER
            """;

        var result = MatchCsvParser.Parse(csv, Teams, utcOffsetMinutes: 0);

        Assert.True(result.HasErrors);
        Assert.Equal(4, result.Rows.Count);
        Assert.Contains("XXX", result.Rows[0].Error);
        Assert.Contains("mismo", result.Rows[1].Error);
        Assert.Contains("Fecha", result.Rows[2].Error);
        Assert.Contains("3 columnas", result.Rows[3].Error);
    }

    [Fact]
    public void Empty_csv_has_errors()
    {
        var result = MatchCsvParser.Parse("   \n  ", Teams);
        Assert.True(result.HasErrors);
        Assert.Empty(result.Rows);
    }
}
