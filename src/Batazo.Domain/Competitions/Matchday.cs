using Batazo.Domain.Common;

namespace Batazo.Domain.Competitions;

public sealed class Matchday
{
    public const int NameMaxLength = 60;

    private Matchday()
    {
    }

    internal static Matchday CreateNumbered(Guid competitionId, int order, int number) => new()
    {
        Id = Guid.NewGuid(),
        CompetitionId = competitionId,
        Order = order,
        Number = number,
        Name = $"Jornada {number}",
        IsSpecial = false,
    };

    internal static Result<Matchday> CreateSpecial(Guid competitionId, int order, string name)
    {
        var normalized = (name ?? string.Empty).Trim();
        if (normalized.Length == 0)
        {
            return Result.Failure<Matchday>(CompetitionErrors.MatchdayNameRequired);
        }

        if (normalized.Length > NameMaxLength)
        {
            return Result.Failure<Matchday>(CompetitionErrors.MatchdayNameTooLong);
        }

        return Result.Success(new Matchday
        {
            Id = Guid.NewGuid(),
            CompetitionId = competitionId,
            Order = order,
            Number = null,
            Name = normalized,
            IsSpecial = true,
        });
    }

    public Guid Id { get; private set; }

    public Guid CompetitionId { get; private set; }

    public int Order { get; private set; }

    public int? Number { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public bool IsSpecial { get; private set; }
}
