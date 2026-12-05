using System.ComponentModel.DataAnnotations;

namespace Batazo.Api.Contracts.Auth;

public sealed record ForgotPasswordRequest
{
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    [MaxLength(256, ErrorMessage = "El correo no puede tener más de {1} caracteres.")]
    public string Email { get; init; } = string.Empty;
}
