using System.ComponentModel.DataAnnotations;
using Batazo.Domain.Competitions;

namespace Batazo.Api.Contracts.Admin.Competitions;

public sealed record SaveCompetitionRequest
{
    [Required(ErrorMessage = "El nombre de la competición es obligatorio.")]
    [MaxLength(Competition.NameMaxLength, ErrorMessage = "El nombre no puede tener más de {1} caracteres.")]
    public string Name { get; init; } = string.Empty;

    [Required(ErrorMessage = "La temporada es obligatoria.")]
    [MaxLength(Competition.SeasonMaxLength, ErrorMessage = "La temporada no puede tener más de {1} caracteres.")]
    public string Season { get; init; } = string.Empty;
}

public sealed record AddCompetitionTeamRequest
{
    [Required(ErrorMessage = "Debes elegir un equipo.")]
    public Guid TeamId { get; init; }
}
