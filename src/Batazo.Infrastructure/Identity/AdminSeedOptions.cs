namespace Batazo.Infrastructure.Identity;

public sealed class AdminSeedOptions
{
    public const string SectionName = "SeedAdmin";

    public string? Email { get; init; }

    public string? Username { get; init; }

    public string? Password { get; init; }
}
