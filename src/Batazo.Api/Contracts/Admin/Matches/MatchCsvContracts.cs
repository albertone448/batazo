using System.ComponentModel.DataAnnotations;

namespace Batazo.Api.Contracts.Admin.Matches;

public sealed record ImportMatchesCsvRequest
{
    [Required(ErrorMessage = "El contenido CSV es obligatorio.")]
    public string CsvContent { get; init; } = string.Empty;

    public Guid? MatchdayId { get; init; }

    public bool CreateNewMatchday { get; init; }

    [StringLength(60, ErrorMessage = "El nombre de la jornada especial no puede superar 60 caracteres.")]
    public string? SpecialMatchdayName { get; init; }

    [Range(-840, 840, ErrorMessage = "El desplazamiento horario es inválido.")]
    public int UtcOffsetMinutes { get; init; }

    public bool DryRun { get; init; }
}

public sealed record ImportMatchCsvRowResponse(
    int LineNumber,
    string HomeCode,
    string AwayCode,
    string? HomeTeamName,
    string? AwayTeamName,
    string RawKickoff,
    DateTimeOffset? KickoffAtUtc,
    string? Error);

public sealed record ImportMatchesCsvResponse(
    bool Imported,
    bool HasErrors,
    int ImportedCount,
    Guid? MatchdayId,
    string? MatchdayName,
    IReadOnlyList<ImportMatchCsvRowResponse> Rows);
