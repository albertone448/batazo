using Batazo.Domain.Common;

namespace Batazo.Domain.Pools;

public static class PoolErrors
{
    public static readonly DomainError NameRequired = DomainError.Validation(
        "pool.name-required",
        "El nombre de la quiniela es obligatorio.");

    public static readonly DomainError NameTooLong = DomainError.Validation(
        "pool.name-too-long",
        "El nombre de la quiniela no puede tener más de 100 caracteres.");

    public static readonly DomainError ScoringRulesInvalid = DomainError.Validation(
        "pool.scoring-rules-invalid",
        "Las reglas de puntaje deben cumplir: exacto ≥ diferencia ≥ resultado ≥ 0.");

    public static readonly DomainError InviteCodeInvalid = DomainError.Validation(
        "pool.invite-code-invalid",
        "El código de invitación debe tener exactamente 8 dígitos.");

    public static readonly DomainError CompetitionArchived = DomainError.Conflict(
        "pool.competition-archived",
        "No se puede crear una quiniela sobre una competición archivada.");

    public static readonly DomainError PoolNotFound = DomainError.NotFound(
        "pool.not-found",
        "No encontramos la quiniela indicada.");

    public static readonly DomainError InvalidInviteCode = DomainError.NotFound(
        "pool.invalid-invite-code",
        "El código de invitación no es válido o ya no está vigente.");

    public static readonly DomainError NotPoolAdmin = DomainError.Forbidden(
        "pool.not-admin",
        "Solo el administrador de esta quiniela puede realizar esta acción.");

    public static readonly DomainError MemberNotFound = DomainError.NotFound(
        "pool.member-not-found",
        "Ese usuario no forma parte de la quiniela.");

    public static readonly DomainError AdminCannotLeave = DomainError.Conflict(
        "pool.admin-cannot-leave",
        "El administrador de la quiniela no puede salir ni expulsarse.");

    public static readonly DomainError InviteCodeGenerationFailed = DomainError.Conflict(
        "pool.invite-code-conflict",
        "No pudimos generar un código de invitación único. Inténtalo de nuevo.");

    public static readonly DomainError PoolFinalized = DomainError.Conflict(
        "pool.finalized",
        "Esta quiniela está finalizada y es de solo lectura.");
}
