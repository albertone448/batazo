using System.Net;
using System.Net.Http.Json;
using Batazo.Api.Contracts.Admin.Matches;
using Batazo.Api.Tests.Infrastructure;
using Batazo.Domain.Competitions;
using Batazo.Infrastructure.Identity;
using Batazo.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Batazo.Api.Tests.Admin;

public sealed class AdminMatchCsvImportTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    private async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = CreateClient();
        var user = await AuthTestHelpers.RegisterAndSignInAsync(client, "csv_admin@example.com", "csv_admin");
        await Factory.AssignRoleAsync(user.Id, Roles.Admin);
        await AuthTestHelpers.LogoutAsync(client);
        Assert.Equal(HttpStatusCode.NoContent, (await AuthTestHelpers.LoginAsync(client, "csv_admin@example.com")).StatusCode);
        return client;
    }

    [Fact]
    public async Task Csv_import_previews_errors_rejects_partial_commits_and_imports_atomically()
    {
        using var adminClient = await CreateAdminClientAsync();
        var (manualCompId, autoCompId) = await SeedCompetitionsAsync();

        // Non-manual competition is rejected with 409.
        var autoRes = await adminClient.PostAsJsonAsync($"/api/admin/competitions/{autoCompId}/matches/import-csv", new ImportMatchesCsvRequest
        {
            CsvContent = "SAP,ALA,2026-10-25 19:00",
            CreateNewMatchday = true,
            DryRun = true,
        });
        Assert.Equal(HttpStatusCode.Conflict, autoRes.StatusCode);

        // Dry run with one valid row and one unknown code returns preview errors and saves nothing.
        var invalidCsv = """
            local,visitante,fecha
            SAP,ALA,2026-10-25 19:00
            SAP,ZZZ,2026-10-25 21:00
            """;

        var previewRes = await adminClient.PostAsJsonAsync($"/api/admin/competitions/{manualCompId}/matches/import-csv", new ImportMatchesCsvRequest
        {
            CsvContent = invalidCsv,
            CreateNewMatchday = true,
            UtcOffsetMinutes = -360,
            DryRun = true,
        });
        Assert.Equal(HttpStatusCode.OK, previewRes.StatusCode);
        var preview = (await previewRes.Content.ReadFromJsonAsync<ImportMatchesCsvResponse>())!;
        Assert.False(preview.Imported);
        Assert.True(preview.HasErrors);
        Assert.Equal(2, preview.Rows.Count);
        Assert.Null(preview.Rows[0].Error);
        Assert.Contains("ZZZ", preview.Rows[1].Error);

        // Attempting real commit with invalid CSV fails (400) and saves 0 matches.
        var badCommit = await adminClient.PostAsJsonAsync($"/api/admin/competitions/{manualCompId}/matches/import-csv", new ImportMatchesCsvRequest
        {
            CsvContent = invalidCsv,
            CreateNewMatchday = true,
            UtcOffsetMinutes = -360,
            DryRun = false,
        });
        Assert.Equal(HttpStatusCode.BadRequest, badCommit.StatusCode);

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
            Assert.Equal(0, await db.Matches.CountAsync(m => m.CompetitionId == manualCompId));
        }

        // Valid CSV into a new numbered matchday imports all matches atomically.
        var validCsv = """
            local,visitante,fecha
            SAP,ALA,2026-10-25 19:00
            ALA,SAP,2026-10-26 20:00
            """;

        var commitRes = await adminClient.PostAsJsonAsync($"/api/admin/competitions/{manualCompId}/matches/import-csv", new ImportMatchesCsvRequest
        {
            CsvContent = validCsv,
            CreateNewMatchday = true,
            UtcOffsetMinutes = -360,
            DryRun = false,
        });
        Assert.Equal(HttpStatusCode.OK, commitRes.StatusCode);
        var imported = (await commitRes.Content.ReadFromJsonAsync<ImportMatchesCsvResponse>())!;
        Assert.True(imported.Imported);
        Assert.False(imported.HasErrors);
        Assert.Equal(2, imported.ImportedCount);
        Assert.NotNull(imported.MatchdayId);
        Assert.Equal("Jornada 1", imported.MatchdayName);

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
            Assert.Equal(2, await db.Matches.CountAsync(m => m.CompetitionId == manualCompId));
        }
    }

    private async Task<(Guid ManualCompId, Guid AutoCompId)> SeedCompetitionsAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
        var now = Factory.TimeProvider.GetUtcNow();

        var t1 = Team.Create("Saprissa", "SAP", "#5A1846", now).Value;
        var t2 = Team.Create("Alajuelense", "ALA", "#C8102E", now).Value;
        db.Teams.AddRange(t1, t2);

        var manual = Competition.Create("Liga CSV Manual", "2026", CompetitionSource.Manual, now).Value;
        manual.AddTeam(t1);
        manual.AddTeam(t2);

        var auto = Competition.Create("LaLiga API", "2026", CompetitionSource.FootballData, now, externalId: "PD").Value;
        auto.AddTeam(t1);
        auto.AddTeam(t2);

        db.Competitions.AddRange(manual, auto);
        await db.SaveChangesAsync();

        return (manual.Id, auto.Id);
    }
}
