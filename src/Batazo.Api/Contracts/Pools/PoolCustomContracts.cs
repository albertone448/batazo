using System.ComponentModel.DataAnnotations;
using Batazo.Api.Contracts.Admin.Matches;

namespace Batazo.Api.Contracts.Pools;

public sealed record CustomPoolTeamOptionResponse(
    Guid Id,
    string Name,
    string Code,
    string Color,
    bool IsPrivate,
    string? CrestUrl = null);

public sealed record CustomPoolCatalogResponse(
    IReadOnlyList<CustomPoolTeamOptionResponse> EnrolledTeams,
    IReadOnlyList<CustomPoolTeamOptionResponse> AvailableGlobalTeams,
    IReadOnlyList<AdminMatchdayResponse> Matchdays,
    IReadOnlyList<AdminMatchResponse> Matches);

public sealed record AttachGlobalTeamRequest
{
    [Required(ErrorMessage = "Selecciona un equipo.")]
    public Guid TeamId { get; init; }
}

public sealed record CreatePrivateTeamRequest
{
    [Required(ErrorMessage = "El nombre del equipo es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Name { get; init; } = string.Empty;

    [Required(ErrorMessage = "El código es obligatorio.")]
    [StringLength(5, MinimumLength = 2, ErrorMessage = "Usa entre 2 y 5 letras o números.")]
    public string Code { get; init; } = string.Empty;

    [Required(ErrorMessage = "El color es obligatorio.")]
    public string Color { get; init; } = "#0C2256";
}
