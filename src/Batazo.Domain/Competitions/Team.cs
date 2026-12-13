using System.Text.RegularExpressions;
using Batazo.Domain.Common;

namespace Batazo.Domain.Competitions;

public sealed partial class Team
{
    public const int NameMaxLength = 100;
    public const int CodeMinLength = 2;
    public const int CodeMaxLength = 5;

    private Team()
    {
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string Code { get; private set; } = string.Empty;

    public string Color { get; private set; } = string.Empty;

    public string? ExternalProvider { get; private set; }

    public string? ExternalId { get; private set; }

    public string? CrestETag { get; private set; }

    public Guid? OwnerCompetitionId { get; private set; }

    public bool IsArchived { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    [GeneratedRegex("^[A-Z0-9]{2,5}$")]
    private static partial Regex CodeRegex();

    [GeneratedRegex("^#[0-9A-F]{6}$")]
    private static partial Regex ColorRegex();

    public static Result<Team> Create(
        string name,
        string code,
        string color,
        DateTimeOffset createdAt,
        string? externalProvider = null,
        string? externalId = null,
        Guid? ownerCompetitionId = null)
    {
        var validation = ValidateDetails(name, code, color, out var normalizedName, out var normalizedCode, out var normalizedColor);
        if (validation.IsFailure)
        {
            return Result.Failure<Team>(validation.Error!);
        }

        return Result.Success(new Team
        {
            Id = Guid.NewGuid(),
            Name = normalizedName,
            Code = normalizedCode,
            Color = normalizedColor,
            ExternalProvider = string.IsNullOrWhiteSpace(externalProvider) ? null : externalProvider.Trim(),
            ExternalId = string.IsNullOrWhiteSpace(externalId) ? null : externalId.Trim(),
            OwnerCompetitionId = ownerCompetitionId,
            IsArchived = false,
            CreatedAt = createdAt,
        });
    }

    public Result UpdateDetails(string name, string code, string color)
    {
        var validation = ValidateDetails(name, code, color, out var normalizedName, out var normalizedCode, out var normalizedColor);
        if (validation.IsFailure)
        {
            return validation;
        }

        Name = normalizedName;
        Code = normalizedCode;
        Color = normalizedColor;
        return Result.Success();
    }

    public void Archive() => IsArchived = true;

    public void Unarchive() => IsArchived = false;

    public void SetCrest(string etag) => CrestETag = etag;

    public void ClearCrest() => CrestETag = null;

    private static Result ValidateDetails(
        string name,
        string code,
        string color,
        out string normalizedName,
        out string normalizedCode,
        out string normalizedColor)
    {
        normalizedName = (name ?? string.Empty).Trim();
        normalizedCode = (code ?? string.Empty).Trim().ToUpperInvariant();
        normalizedColor = (color ?? string.Empty).Trim().ToUpperInvariant();

        if (normalizedName.Length == 0)
        {
            return Result.Failure(CompetitionErrors.TeamNameRequired);
        }

        if (normalizedName.Length > NameMaxLength)
        {
            return Result.Failure(CompetitionErrors.TeamNameTooLong);
        }

        if (!CodeRegex().IsMatch(normalizedCode))
        {
            return Result.Failure(CompetitionErrors.TeamCodeInvalid);
        }

        if (!ColorRegex().IsMatch(normalizedColor))
        {
            return Result.Failure(CompetitionErrors.TeamColorInvalid);
        }

        return Result.Success();
    }
}
