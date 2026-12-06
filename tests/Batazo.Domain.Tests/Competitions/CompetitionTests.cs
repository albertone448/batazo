using Batazo.Domain.Competitions;

namespace Batazo.Domain.Tests.Competitions;

public sealed class CompetitionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public void AddTeam_rejects_duplicate_team_and_duplicate_code_in_same_competition()
    {
        var competition = Competition.Create("Primera División", "Apertura 2026", CompetitionSource.Manual, Now).Value;
        var saprissa = Team.Create("Saprissa", "SAP", "#7B1E3A", Now).Value;
        var sameCodeTeam = Team.Create("San Pedro", "SAP", "#112233", Now).Value;

        Assert.True(competition.AddTeam(saprissa).IsSuccess);

        var duplicateTeam = competition.AddTeam(saprissa);
        Assert.True(duplicateTeam.IsFailure);
        Assert.Equal(CompetitionErrors.TeamAlreadyInCompetition.Code, duplicateTeam.Error!.Code);

        var duplicateCode = competition.AddTeam(sameCodeTeam);
        Assert.True(duplicateCode.IsFailure);
        Assert.Equal(CompetitionErrors.DuplicateTeamCodeInCompetition.Code, duplicateCode.Error!.Code);
    }

    [Fact]
    public void AddTeam_rejects_archived_team()
    {
        var competition = Competition.Create("Primera División", "Apertura 2026", CompetitionSource.Manual, Now).Value;
        var archived = Team.Create("Herediano", "HER", "#F5C400", Now).Value;
        archived.Archive();

        var result = competition.AddTeam(archived);

        Assert.True(result.IsFailure);
        Assert.Equal(CompetitionErrors.TeamArchived.Code, result.Error!.Code);
    }

    [Fact]
    public void RemoveTeam_fails_when_team_has_matches_and_succeeds_otherwise()
    {
        var competition = Competition.Create("Primera División", "Apertura 2026", CompetitionSource.Manual, Now).Value;
        var team = Team.Create("Cartaginés", "CSC", "#0047AB", Now).Value;
        competition.AddTeam(team);

        var blocked = competition.RemoveTeam(team.Id, hasMatchesInCompetition: true);
        Assert.True(blocked.IsFailure);
        Assert.Equal(CompetitionErrors.TeamHasMatchesInCompetition.Code, blocked.Error!.Code);

        var removed = competition.RemoveTeam(team.Id, hasMatchesInCompetition: false);
        Assert.True(removed.IsSuccess);
        Assert.Empty(competition.Teams);
    }

    [Fact]
    public void Matchdays_append_in_single_sequence_for_numbered_and_special()
    {
        var competition = Competition.Create("Primera División", "Apertura 2026", CompetitionSource.Manual, Now).Value;

        var md1 = competition.AddNumberedMatchday();
        var md2 = competition.AddNumberedMatchday();
        var semi = competition.AddSpecialMatchday("Semifinal").Value;
        var md3 = competition.AddNumberedMatchday();
        var final = competition.AddSpecialMatchday("Gran final").Value;

        Assert.Equal((1, 1, "Jornada 1", false), (md1.Order, md1.Number, md1.Name, md1.IsSpecial));
        Assert.Equal((2, 2, "Jornada 2", false), (md2.Order, md2.Number, md2.Name, md2.IsSpecial));
        Assert.Equal((3, (int?)null, "Semifinal", true), (semi.Order, semi.Number, semi.Name, semi.IsSpecial));
        Assert.Equal((4, 3, "Jornada 3", false), (md3.Order, md3.Number, md3.Name, md3.IsSpecial));
        Assert.Equal((5, (int?)null, "Gran final", true), (final.Order, final.Number, final.Name, final.IsSpecial));
    }

    [Fact]
    public void AddSpecialMatchday_rejects_blank_name()
    {
        var competition = Competition.Create("Primera División", "Apertura 2026", CompetitionSource.Manual, Now).Value;

        var result = competition.AddSpecialMatchday("   ");

        Assert.True(result.IsFailure);
        Assert.Equal(CompetitionErrors.MatchdayNameRequired.Code, result.Error!.Code);
    }
}
