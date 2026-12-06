using Batazo.Domain.Common;

namespace Batazo.Domain.Competitions;

public static class CompetitionErrors
{
    // Teams
    public static readonly DomainError TeamNameRequired = DomainError.Validation(
        "team.name-required",
        "El nombre del equipo es obligatorio.");

    public static readonly DomainError TeamNameTooLong = DomainError.Validation(
        "team.name-too-long",
        "El nombre del equipo no puede tener más de 100 caracteres.");

    public static readonly DomainError TeamCodeInvalid = DomainError.Validation(
        "team.code-invalid",
        "El código del equipo debe tener entre 2 y 5 letras o números sin tildes.");

    public static readonly DomainError TeamColorInvalid = DomainError.Validation(
        "team.color-invalid",
        "El color del equipo debe tener el formato hexadecimal #RRGGBB.");

    public static readonly DomainError TeamNotFound = DomainError.NotFound(
        "team.not-found",
        "No encontramos el equipo indicado.");

    public static readonly DomainError TeamCodeConflictInCompetition = DomainError.Conflict(
        "team.code-conflict",
        "Ese código ya lo usa otro equipo en una de las competiciones donde participa.");

    // Competitions
    public static readonly DomainError CompetitionNameRequired = DomainError.Validation(
        "competition.name-required",
        "El nombre de la competición es obligatorio.");

    public static readonly DomainError CompetitionNameTooLong = DomainError.Validation(
        "competition.name-too-long",
        "El nombre de la competición no puede tener más de 120 caracteres.");

    public static readonly DomainError CompetitionSeasonRequired = DomainError.Validation(
        "competition.season-required",
        "La temporada es obligatoria.");

    public static readonly DomainError CompetitionSeasonTooLong = DomainError.Validation(
        "competition.season-too-long",
        "La temporada no puede tener más de 50 caracteres.");

    public static readonly DomainError CompetitionNotFound = DomainError.NotFound(
        "competition.not-found",
        "No encontramos la competición indicada.");

    public static readonly DomainError TeamAlreadyInCompetition = DomainError.Conflict(
        "competition.team-already-added",
        "Ese equipo ya participa en la competición.");

    public static readonly DomainError DuplicateTeamCodeInCompetition = DomainError.Conflict(
        "competition.duplicate-team-code",
        "Ya existe otro equipo con ese mismo código en la competición.");

    public static readonly DomainError TeamNotInCompetition = DomainError.NotFound(
        "competition.team-not-found",
        "Ese equipo no forma parte de la competición.");

    public static readonly DomainError TeamHasMatchesInCompetition = DomainError.Conflict(
        "competition.team-has-matches",
        "No se puede quitar un equipo que ya tiene partidos en esta competición.");

    public static readonly DomainError TeamArchived = DomainError.Conflict(
        "competition.team-archived",
        "No se puede agregar un equipo archivado a la competición.");

    // Matchdays
    public static readonly DomainError MatchdayNameRequired = DomainError.Validation(
        "matchday.name-required",
        "El nombre de la jornada especial es obligatorio.");

    public static readonly DomainError MatchdayNameTooLong = DomainError.Validation(
        "matchday.name-too-long",
        "El nombre de la jornada no puede tener más de 60 caracteres.");

    public static readonly DomainError MatchdayNotFound = DomainError.NotFound(
        "matchday.not-found",
        "No encontramos la jornada indicada.");

    // Matches
    public static readonly DomainError MatchSameTeam = DomainError.Validation(
        "match.same-team",
        "El equipo local y el visitante deben ser distintos.");

    public static readonly DomainError MatchScoreNegative = DomainError.Validation(
        "match.score-negative",
        "Los goles no pueden ser negativos.");

    public static readonly DomainError MatchNotFound = DomainError.NotFound(
        "match.not-found",
        "No encontramos el partido indicado.");

    public static readonly DomainError MatchAlreadyStarted = DomainError.Conflict(
        "match.already-started",
        "El partido ya inició; no se pueden cambiar sus equipos ni eliminarlo.");

    public static readonly DomainError MatchInvalidTransition = DomainError.Conflict(
        "match.invalid-transition",
        "No se puede cambiar el partido al estado indicado desde su estado actual.");

    public static readonly DomainError MatchNotFinished = DomainError.Conflict(
        "match.not-finished",
        "Solo se puede corregir el marcador de un partido finalizado.");

    public static readonly DomainError MatchCannotReschedule = DomainError.Conflict(
        "match.cannot-reschedule",
        "No se puede reprogramar un partido finalizado o cancelado.");

    public static readonly DomainError MatchConcurrencyConflict = DomainError.Conflict(
        "match.concurrency-conflict",
        "Otro cambio modificó este partido antes. Recarga y vuelve a intentarlo.");
}
