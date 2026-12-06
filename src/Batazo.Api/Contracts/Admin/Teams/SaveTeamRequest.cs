using System.ComponentModel.DataAnnotations;
using Batazo.Domain.Competitions;

namespace Batazo.Api.Contracts.Admin.Teams;

public sealed record SaveTeamRequest
{
    [Required(ErrorMessage = "El nombre del equipo es obligatorio.")]
    [MaxLength(Team.NameMaxLength, ErrorMessage = "El nombre del equipo no puede tener más de {1} caracteres.")]
    public string Name { get; init; } = string.Empty;

    [Required(ErrorMessage = "El código del equipo es obligatorio.")]
    [MaxLength(Team.CodeMaxLength, ErrorMessage = "El código no puede tener más de {1} caracteres.")]
    public string Code { get; init; } = string.Empty;

    [Required(ErrorMessage = "El color del equipo es obligatorio.")]
    [MaxLength(7, ErrorMessage = "El color debe tener el formato #RRGGBB.")]
    public string Color { get; init; } = string.Empty;
}
