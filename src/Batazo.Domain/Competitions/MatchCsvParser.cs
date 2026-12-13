using System.Globalization;

namespace Batazo.Domain.Competitions;

public sealed record ParsedMatchCsvRow(
    int LineNumber,
    string HomeCode,
    string AwayCode,
    string RawKickoff,
    Guid? HomeTeamId,
    Guid? AwayTeamId,
    DateTimeOffset? KickoffAtUtc,
    string? Error);

public sealed record MatchCsvParseResult(
    IReadOnlyList<ParsedMatchCsvRow> Rows)
{
    public bool HasErrors => Rows.Count == 0 || Rows.Any(r => r.Error is not null);
}

public static class MatchCsvParser
{
    private static readonly string[] LocalDateFormats =
    [
        "yyyy-MM-dd HH:mm",
        "yyyy-MM-dd HH:mm:ss",
        "yyyy-MM-dd'T'HH:mm",
        "yyyy-MM-dd'T'HH:mm:ss",
    ];

    public static MatchCsvParseResult Parse(
        string? csvContent,
        IReadOnlyDictionary<string, Guid> teamIdsByCode,
        int utcOffsetMinutes = 0)
    {
        if (string.IsNullOrWhiteSpace(csvContent))
        {
            return new MatchCsvParseResult([]);
        }

        var normalizedLookup = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in teamIdsByCode)
        {
            normalizedLookup[kv.Key.Trim()] = kv.Value;
        }

        var defaultOffset = TimeSpan.FromMinutes(Math.Clamp(utcOffsetMinutes, -14 * 60, 14 * 60));
        var rows = new List<ParsedMatchCsvRow>();
        var lines = csvContent.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

        var sawNonEmptyLine = false;
        for (var i = 0; i < lines.Length; i++)
        {
            var rawLine = lines[i].Trim();
            if (string.IsNullOrWhiteSpace(rawLine))
            {
                continue;
            }

            var lineNumber = i + 1;
            var separator = rawLine.Contains(';') && !rawLine.Contains(',') ? ';' : ',';
            var parts = rawLine.Split(separator).Select(p => p.Trim().Trim('"')).ToArray();

            if (!sawNonEmptyLine)
            {
                sawNonEmptyLine = true;
                if (IsHeaderRow(parts))
                {
                    continue;
                }
            }

            if (parts.Length != 3)
            {
                rows.Add(new ParsedMatchCsvRow(
                    lineNumber,
                    parts.ElementAtOrDefault(0) ?? string.Empty,
                    parts.ElementAtOrDefault(1) ?? string.Empty,
                    parts.ElementAtOrDefault(2) ?? string.Empty,
                    null,
                    null,
                    null,
                    "La fila debe tener exactamente 3 columnas: código local, código visitante y fecha/hora."));
                continue;
            }

            var homeCode = parts[0].ToUpperInvariant();
            var awayCode = parts[1].ToUpperInvariant();
            var rawKickoff = parts[2];

            var errors = new List<string>();
            Guid? homeId = normalizedLookup.TryGetValue(homeCode, out var hId) ? hId : null;
            Guid? awayId = normalizedLookup.TryGetValue(awayCode, out var aId) ? aId : null;

            if (homeId is null)
            {
                errors.Add($"El código local '{homeCode}' no pertenece a la competición.");
            }

            if (awayId is null)
            {
                errors.Add($"El código visitante '{awayCode}' no pertenece a la competición.");
            }

            if (homeId is not null && awayId is not null && homeId == awayId)
            {
                errors.Add("El equipo local y el visitante no pueden ser el mismo.");
            }

            var kickoffUtc = ParseKickoffUtc(rawKickoff, defaultOffset);
            if (kickoffUtc is null)
            {
                errors.Add("Fecha y hora inválidas. Usa el formato AAAA-MM-DD HH:mm o ISO-8601.");
            }

            rows.Add(new ParsedMatchCsvRow(
                lineNumber,
                homeCode,
                awayCode,
                rawKickoff,
                homeId,
                awayId,
                kickoffUtc,
                errors.Count == 0 ? null : string.Join(" ", errors)));
        }

        return new MatchCsvParseResult(rows);
    }

    private static bool IsHeaderRow(string[] parts)
    {
        if (parts.Length < 2)
        {
            return false;
        }

        var first = parts[0].ToLowerInvariant();
        return first is "local" or "home" or "home_code" or "homecode" or "codigo_local";
    }

    private static DateTimeOffset? ParseKickoffUtc(string raw, TimeSpan defaultOffset)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        // Explicit offset or trailing Z -> parse directly as DateTimeOffset
        if (raw.EndsWith('Z') || raw.EndsWith('z')
            || (raw.Length > 10 && (raw[10..].Contains('+') || raw[10..].Contains('-'))))
        {
            return DateTimeOffset.TryParse(
                raw,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var dto)
                ? dto.ToUniversalTime()
                : null;
        }

        if (DateTime.TryParseExact(
                raw,
                LocalDateFormats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var localDt))
        {
            return new DateTimeOffset(localDt, defaultOffset).ToUniversalTime();
        }

        return null;
    }
}
