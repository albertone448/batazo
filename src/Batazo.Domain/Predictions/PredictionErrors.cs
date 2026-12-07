using Batazo.Domain.Common;

namespace Batazo.Domain.Predictions;

public static class PredictionErrors
{
    public static readonly DomainError InvalidGoals = DomainError.Validation(
        "prediction.invalid-goals",
        "Los goles deben ser enteros entre 0 y 20.");

    public static readonly DomainError MatchClosed = DomainError.Conflict(
        "prediction.closed",
        "El partido ya cerró; no se pueden registrar ni editar pronósticos.");

    public static readonly DomainError MatchNotInCompetition = DomainError.NotFound(
        "prediction.match-not-in-competition",
        "El partido no pertenece a la competición de esta quiniela.");

    public static readonly DomainError OthersNotVisibleYet = DomainError.Conflict(
        "prediction.not-visible-yet",
        "Los pronósticos de los demás solo son visibles cuando el partido finaliza.");
}
