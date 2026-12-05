using System.ComponentModel.DataAnnotations;

namespace Batazo.Infrastructure.Email;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    [Required(ErrorMessage = "Email:Host is required.")]
    public string Host { get; init; } = string.Empty;

    [Range(1, 65535, ErrorMessage = "Email:Port must be between 1 and 65535.")]
    public int Port { get; init; }

    public bool UseStartTls { get; init; }

    public string? Username { get; init; }

    public string? Password { get; init; }

    [Required(ErrorMessage = "Email:FromAddress is required.")]
    [EmailAddress(ErrorMessage = "Email:FromAddress must be a valid email address.")]
    public string FromAddress { get; init; } = string.Empty;

    [Required(ErrorMessage = "Email:FromName is required.")]
    public string FromName { get; init; } = string.Empty;
}
