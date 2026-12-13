using Batazo.Domain.Common;

namespace Batazo.Domain.Competitions;

public sealed class Competition
{
    public const int NameMaxLength = 120;
    public const int SeasonMaxLength = 50;

    private readonly List<CompetitionTeam> _teams = [];
    private readonly List<Matchday> _matchdays = [];

    private Competition()
    {
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string Season { get; private set; } = string.Empty;

    public CompetitionSource Source { get; private set; }

    public string? ExternalProvider { get; private set; }

    public string? ExternalId { get; private set; }

    public bool IsArchived { get; private set; }

    public bool IsCustom { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyCollection<CompetitionTeam> Teams => _teams;

    public IReadOnlyCollection<Matchday> Matchdays => _matchdays;

    public static Result<Competition> Create(
        string name,
        string season,
        CompetitionSource source,
        DateTimeOffset createdAt,
        string? externalProvider = null,
        string? externalId = null,
        bool isCustom = false)
    {
        var validation = ValidateDetails(name, season, out var normalizedName, out var normalizedSeason);
        if (validation.IsFailure)
        {
            return Result.Failure<Competition>(validation.Error!);
        }

        return Result.Success(new Competition
        {
            Id = Guid.NewGuid(),
            Name = normalizedName,
            Season = normalizedSeason,
            Source = source,
            ExternalProvider = string.IsNullOrWhiteSpace(externalProvider) ? null : externalProvider.Trim(),
            ExternalId = string.IsNullOrWhiteSpace(externalId) ? null : externalId.Trim(),
            IsArchived = false,
            IsCustom = isCustom,
            CreatedAt = createdAt,
        });
    }

    public Result UpdateDetails(string name, string season)
    {
        var validation = ValidateDetails(name, season, out var normalizedName, out var normalizedSeason);
        if (validation.IsFailure)
        {
            return validation;
        }

        Name = normalizedName;
        Season = normalizedSeason;
        return Result.Success();
    }

    public Result<CompetitionTeam> AddTeam(Team team)
    {
        if (team.IsArchived)
        {
            return Result.Failure<CompetitionTeam>(CompetitionErrors.TeamArchived);
        }

        if (_teams.Any(ct => ct.TeamId == team.Id))
        {
            return Result.Failure<CompetitionTeam>(CompetitionErrors.TeamAlreadyInCompetition);
        }

        if (_teams.Any(ct => string.Equals(ct.TeamCode, team.Code, StringComparison.OrdinalIgnoreCase)))
        {
            return Result.Failure<CompetitionTeam>(CompetitionErrors.DuplicateTeamCodeInCompetition);
        }

        var entry = new CompetitionTeam(Id, team.Id, team.Code);
        _teams.Add(entry);
        return Result.Success(entry);
    }

    public Result RemoveTeam(Guid teamId, bool hasMatchesInCompetition)
    {
        var entry = _teams.FirstOrDefault(ct => ct.TeamId == teamId);
        if (entry is null)
        {
            return Result.Failure(CompetitionErrors.TeamNotInCompetition);
        }

        if (hasMatchesInCompetition)
        {
            return Result.Failure(CompetitionErrors.TeamHasMatchesInCompetition);
        }

        _teams.Remove(entry);
        return Result.Success();
    }

    public Matchday AddNumberedMatchday()
    {
        var nextOrder = _matchdays.Count == 0 ? 1 : _matchdays.Max(m => m.Order) + 1;
        var nextNumber = _matchdays.Where(m => m.Number.HasValue).Select(m => m.Number!.Value).DefaultIfEmpty(0).Max() + 1;
        var matchday = Matchday.CreateNumbered(Id, nextOrder, nextNumber);
        _matchdays.Add(matchday);
        return matchday;
    }

    public Result<Matchday> AddSpecialMatchday(string name)
    {
        var nextOrder = _matchdays.Count == 0 ? 1 : _matchdays.Max(m => m.Order) + 1;
        var created = Matchday.CreateSpecial(Id, nextOrder, name);
        if (created.IsFailure)
        {
            return created;
        }

        _matchdays.Add(created.Value);
        return created;
    }

    public void Archive() => IsArchived = true;

    public void Unarchive() => IsArchived = false;

    private static Result ValidateDetails(
        string name,
        string season,
        out string normalizedName,
        out string normalizedSeason)
    {
        normalizedName = (name ?? string.Empty).Trim();
        normalizedSeason = (season ?? string.Empty).Trim();

        if (normalizedName.Length == 0)
        {
            return Result.Failure(CompetitionErrors.CompetitionNameRequired);
        }

        if (normalizedName.Length > NameMaxLength)
        {
            return Result.Failure(CompetitionErrors.CompetitionNameTooLong);
        }

        if (normalizedSeason.Length == 0)
        {
            return Result.Failure(CompetitionErrors.CompetitionSeasonRequired);
        }

        if (normalizedSeason.Length > SeasonMaxLength)
        {
            return Result.Failure(CompetitionErrors.CompetitionSeasonTooLong);
        }

        return Result.Success();
    }
}
