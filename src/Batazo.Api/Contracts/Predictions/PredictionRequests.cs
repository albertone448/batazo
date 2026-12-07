using System.ComponentModel.DataAnnotations;
using Batazo.Domain.Predictions;

namespace Batazo.Api.Contracts.Predictions;

public sealed record PredictionInputItem
{
    [Required(ErrorMessage = "El partido es obligatorio.")]
    public Guid MatchId { get; init; }

    [Range(PredictionRules.MinGoals, PredictionRules.MaxGoals, ErrorMessage = "Los goles del local deben estar entre 0 y 20.")]
    public int HomeGoals { get; init; }

    [Range(PredictionRules.MinGoals, PredictionRules.MaxGoals, ErrorMessage = "Los goles del visitante deben estar entre 0 y 20.")]
    public int AwayGoals { get; init; }
}

public sealed record SavePredictionsBatchRequest
{
    [Required(ErrorMessage = "Debes enviar al menos un pronóstico.")]
    [MinLength(1, ErrorMessage = "Debes enviar al menos un pronóstico.")]
    public IReadOnlyList<PredictionInputItem> Items { get; init; } = [];
}
