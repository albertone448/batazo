using System.ComponentModel.DataAnnotations;

namespace Batazo.Api.Configuration;

public sealed class AppOptions
{
    public const string SectionName = "App";

    [Required(ErrorMessage = "App:PublicBaseUrl is required.")]
    [Url(ErrorMessage = "App:PublicBaseUrl must be a valid URL.")]
    public string PublicBaseUrl { get; init; } = string.Empty;
}
