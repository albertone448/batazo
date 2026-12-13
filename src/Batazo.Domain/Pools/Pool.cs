using Batazo.Domain.Common;

namespace Batazo.Domain.Pools;

public sealed class Pool
{
    public const int NameMaxLength = 100;

    private Pool()
    {
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public Guid CompetitionId { get; private set; }

    public Guid AdminUserId { get; private set; }

    public string InviteCode { get; private set; } = string.Empty;

    public ScoringRules ScoringRules { get; private set; } = ScoringRules.Default;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? FinalizedAt { get; private set; }

    public bool IsFinalized => FinalizedAt.HasValue;

    public static Result<Pool> Create(
        string name,
        Guid competitionId,
        Guid adminUserId,
        string inviteCode,
        ScoringRules scoringRules,
        DateTimeOffset createdAt)
    {
        var normalizedName = (name ?? string.Empty).Trim();
        if (normalizedName.Length == 0)
        {
            return Result.Failure<Pool>(PoolErrors.NameRequired);
        }

        if (normalizedName.Length > NameMaxLength)
        {
            return Result.Failure<Pool>(PoolErrors.NameTooLong);
        }

        var normalizedCode = (inviteCode ?? string.Empty).Trim();
        if (!InviteCodeGenerator.IsValid(normalizedCode))
        {
            return Result.Failure<Pool>(PoolErrors.InviteCodeInvalid);
        }

        return Result.Success(new Pool
        {
            Id = Guid.NewGuid(),
            Name = normalizedName,
            CompetitionId = competitionId,
            AdminUserId = adminUserId,
            InviteCode = normalizedCode,
            ScoringRules = scoringRules with { },
            CreatedAt = createdAt.ToUniversalTime(),
        });
    }

    public Result RegenerateInviteCode(string newInviteCode)
    {
        var normalizedCode = (newInviteCode ?? string.Empty).Trim();
        if (!InviteCodeGenerator.IsValid(normalizedCode))
        {
            return Result.Failure(PoolErrors.InviteCodeInvalid);
        }

        InviteCode = normalizedCode;
        return Result.Success();
    }

    public void Finalize(DateTimeOffset finalizedAt) => FinalizedAt = finalizedAt.ToUniversalTime();

    public void Reopen() => FinalizedAt = null;
}
