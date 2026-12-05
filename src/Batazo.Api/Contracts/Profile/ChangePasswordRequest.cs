using System.ComponentModel.DataAnnotations;

namespace Batazo.Api.Contracts.Profile;

public sealed record ChangePasswordRequest
{
    [Required(ErrorMessage = "La contraseña actual es obligatoria.")]
    [MaxLength(128, ErrorMessage = "La contraseña no puede tener más de {1} caracteres.")]
    public string CurrentPassword { get; init; } = string.Empty;

    [Required(ErrorMessage = "La contraseña nueva es obligatoria.")]
    [MaxLength(128, ErrorMessage = "La contraseña no puede tener más de {1} caracteres.")]
    public string NewPassword { get; init; } = string.Empty;

    [Required(ErrorMessage = "Confirma la contraseña nueva.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Las contraseñas no coinciden.")]
    public string ConfirmPassword { get; init; } = string.Empty;
}
