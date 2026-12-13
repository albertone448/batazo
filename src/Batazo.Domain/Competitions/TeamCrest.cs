using System.Security.Cryptography;
using Batazo.Domain.Common;

namespace Batazo.Domain.Competitions;

public sealed class TeamCrest
{
    public const int MaxSizeBytes = 200 * 1024;

    private TeamCrest()
    {
    }

    public Guid TeamId { get; private set; }

    public string ContentType { get; private set; } = string.Empty;

    public byte[] Data { get; private set; } = [];

    public string ETag { get; private set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; private set; }

    public static Result<TeamCrest> Create(Guid teamId, byte[] data, DateTimeOffset updatedAt)
    {
        var validated = TeamCrestValidator.Validate(data);
        if (validated.IsFailure)
        {
            return Result.Failure<TeamCrest>(validated.Error!);
        }

        return Result.Success(new TeamCrest
        {
            TeamId = teamId,
            ContentType = validated.Value,
            Data = data,
            ETag = ComputeETag(data),
            UpdatedAt = updatedAt.ToUniversalTime(),
        });
    }

    public Result Update(byte[] data, DateTimeOffset updatedAt)
    {
        var validated = TeamCrestValidator.Validate(data);
        if (validated.IsFailure)
        {
            return Result.Failure(validated.Error!);
        }

        ContentType = validated.Value;
        Data = data;
        ETag = ComputeETag(data);
        UpdatedAt = updatedAt.ToUniversalTime();
        return Result.Success();
    }

    private static string ComputeETag(byte[] data)
    {
        var hash = SHA256.HashData(data);
        return Convert.ToHexString(hash.AsSpan(0, 8)).ToLowerInvariant();
    }
}

public static class TeamCrestValidator
{
    public static readonly DomainError Empty = new(
        "team.crest-empty",
        "El archivo del escudo está vacío.",
        DomainErrorType.Validation);

    public static readonly DomainError TooLarge = new(
        "team.crest-too-large",
        "El escudo no puede superar 200 KB.",
        DomainErrorType.Validation);

    public static readonly DomainError UnsupportedFormat = new(
        "team.crest-unsupported-format",
        "Solo se permiten imágenes PNG, JPG o WebP.",
        DomainErrorType.Validation);

    /// <summary>
    /// Validates size (&lt;= 200 KB) and detects PNG, JPEG, or WebP from magic bytes.
    /// </summary>
    public static Result<string> Validate(ReadOnlySpan<byte> data)
    {
        if (data.IsEmpty)
        {
            return Result.Failure<string>(Empty);
        }

        if (data.Length > TeamCrest.MaxSizeBytes)
        {
            return Result.Failure<string>(TooLarge);
        }

        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (data.Length >= 8
            && data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47
            && data[4] == 0x0D && data[5] == 0x0A && data[6] == 0x1A && data[7] == 0x0A)
        {
            return Result.Success("image/png");
        }

        // JPEG: FF D8 FF
        if (data.Length >= 3
            && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
        {
            return Result.Success("image/jpeg");
        }

        // WebP: RIFF....WEBP
        if (data.Length >= 12
            && data[0] == 0x52 && data[1] == 0x49 && data[2] == 0x46 && data[3] == 0x46
            && data[8] == 0x57 && data[9] == 0x45 && data[10] == 0x42 && data[11] == 0x50)
        {
            return Result.Success("image/webp");
        }

        return Result.Failure<string>(UnsupportedFormat);
    }
}
