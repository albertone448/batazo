using System.ComponentModel.DataAnnotations;

namespace Batazo.Api.Contracts.Auth;

public sealed record ResetPasswordRequest
{
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    [MaxLength(256, ErrorMessage = "El correo no puede tener más de {1} caracteres.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "El enlace de restablecimiento no es válido.")]
    [MaxLength(2048, ErrorMessage = "El enlace de restablecimiento no es válido.")]
    public string Token { get; init; } = string.Empty;

    [Required(ErrorMessage = "La contraseña nueva es obligatoria.")]
    [MaxLength(128, ErrorMessage = "La contraseña no puede tener más de {1} caracteres.")]
    public string NewPassword { get; init; } = string.Empty;

    [Required(ErrorMessage = "Confirma la contraseña nueva.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Las contraseñas no coinciden.")]
    public string ConfirmPassword { get; init; } = string.Empty;
}
