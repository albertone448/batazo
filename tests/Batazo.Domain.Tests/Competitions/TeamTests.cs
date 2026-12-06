using Batazo.Domain.Competitions;

namespace Batazo.Domain.Tests.Competitions;

public sealed class TeamTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_normalizes_name_code_and_color()
    {
        var result = Team.Create("  Deportivo Saprissa  ", " sap ", " #7b1e3a ", Now);

        Assert.True(result.IsSuccess);
        Assert.Equal("Deportivo Saprissa", result.Value.Name);
        Assert.Equal("SAP", result.Value.Code);
        Assert.Equal("#7B1E3A", result.Value.Color);
        Assert.False(result.Value.IsArchived);
    }

    [Theory]
    [InlineData("", "SAP", "#7B1E3A", "team.name-required")]
    [InlineData("   ", "SAP", "#7B1E3A", "team.name-required")]
    [InlineData("Saprissa", "S", "#7B1E3A", "team.code-invalid")]
    [InlineData("Saprissa", "SAPRISSA", "#7B1E3A", "team.code-invalid")]
    [InlineData("Saprissa", "SA-P", "#7B1E3A", "team.code-invalid")]
    [InlineData("Saprissa", "SAP", "7B1E3A", "team.color-invalid")]
    [InlineData("Saprissa", "SAP", "#GGG000", "team.color-invalid")]
    [InlineData("Saprissa", "SAP", "#7B1", "team.color-invalid")]
    public void Create_rejects_invalid_inputs(string name, string code, string color, string expectedCode)
    {
        var result = Team.Create(name, code, color, Now);

        Assert.True(result.IsFailure);
        Assert.Equal(expectedCode, result.Error!.Code);
    }

    [Fact]
    public void UpdateDetails_updates_visual_fields_even_when_archived()
    {
        var team = Team.Create("Alajuelense", "LDA", "#D61F26", Now).Value;
        team.Archive();

        var updated = team.UpdateDetails("LD Alajuelense", "ala", "#cc0000");

        Assert.True(updated.IsSuccess);
        Assert.Equal("LD Alajuelense", team.Name);
        Assert.Equal("ALA", team.Code);
        Assert.Equal("#CC0000", team.Color);
    }
}
