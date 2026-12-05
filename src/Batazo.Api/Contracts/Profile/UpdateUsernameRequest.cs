using System.ComponentModel.DataAnnotations;

namespace Batazo.Api.Contracts.Profile;

public sealed record UpdateUsernameRequest
{
    [Required(ErrorMessage = "El nombre de usuario es obligatorio.")]
    public string Username { get; init; } = string.Empty;
}
