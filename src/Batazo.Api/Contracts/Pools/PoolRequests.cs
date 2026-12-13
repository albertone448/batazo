using System.ComponentModel.DataAnnotations;
using Batazo.Domain.Pools;

namespace Batazo.Api.Contracts.Pools;

public sealed record CreatePoolRequest
{
    [Required(ErrorMessage = "El nombre de la quiniela es obligatorio.")]
    [StringLength(Pool.NameMaxLength, ErrorMessage = "El nombre de la quiniela no puede tener más de 100 caracteres.")]
    public string Name { get; init; } = string.Empty;

    public Guid? CompetitionId { get; init; }

    public bool IsCustom { get; init; }

    [StringLength(120, ErrorMessage = "El nombre de la competición privada no puede tener más de 120 caracteres.")]
    public string? CustomCompetitionName { get; init; }

    public int ExactPoints { get; init; } = ScoringRules.DefaultExactPoints;

    public int DifferencePoints { get; init; } = ScoringRules.DefaultDifferencePoints;

    public int OutcomePoints { get; init; } = ScoringRules.DefaultOutcomePoints;
}

public sealed record JoinPoolRequest
{
    [Required(ErrorMessage = "El código de invitación es obligatorio.")]
    public string InviteCode { get; init; } = string.Empty;
}
