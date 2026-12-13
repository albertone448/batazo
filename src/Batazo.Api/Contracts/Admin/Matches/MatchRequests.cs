using System.ComponentModel.DataAnnotations;
using Batazo.Domain.Competitions;

namespace Batazo.Api.Contracts.Admin.Matches;

public sealed record CreateMatchdayRequest
{
    public bool IsSpecial { get; init; }

    [StringLength(Matchday.NameMaxLength, ErrorMessage = "El nombre de la jornada no puede tener más de 60 caracteres.")]
    public string? Name { get; init; }
}

public sealed record CreateMatchRequest
{
    [Required(ErrorMessage = "La jornada es obligatoria.")]
    public Guid MatchdayId { get; init; }

    [Required(ErrorMessage = "El equipo local es obligatorio.")]
    public Guid HomeTeamId { get; init; }

    [Required(ErrorMessage = "El equipo visitante es obligatorio.")]
    public Guid AwayTeamId { get; init; }

    [Required(ErrorMessage = "La fecha y hora del partido son obligatorias.")]
    public DateTimeOffset KickoffAt { get; init; }
}

public sealed record UpdateMatchRequest
{
    [Required(ErrorMessage = "La jornada es obligatoria.")]
    public Guid MatchdayId { get; init; }

    [Required(ErrorMessage = "El equipo local es obligatorio.")]
    public Guid HomeTeamId { get; init; }

    [Required(ErrorMessage = "El equipo visitante es obligatorio.")]
    public Guid AwayTeamId { get; init; }

    [Required(ErrorMessage = "La fecha y hora del partido son obligatorias.")]
    public DateTimeOffset KickoffAt { get; init; }

    public uint Version { get; init; }
}

public sealed record SetMatchResultRequest
{
    [Range(0, 99, ErrorMessage = "Los goles del local deben ser un número entre 0 y 99.")]
    public int HomeScore { get; init; }

    [Range(0, 99, ErrorMessage = "Los goles del visitante deben ser un número entre 0 y 99.")]
    public int AwayScore { get; init; }

    public uint Version { get; init; }
}

public sealed record ChangeMatchStatusRequest
{
    [Required(ErrorMessage = "La acción de estado es obligatoria.")]
    public string Action { get; init; } = string.Empty;

    public DateTimeOffset? NewKickoffAt { get; init; }

    public uint Version { get; init; }
}
