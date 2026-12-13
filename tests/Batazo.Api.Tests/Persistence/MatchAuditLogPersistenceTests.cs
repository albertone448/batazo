using Batazo.Api.Tests.Infrastructure;
using Batazo.Domain.Competitions;
using Batazo.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Batazo.Api.Tests.Persistence;

public sealed class MatchAuditLogPersistenceTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Match_audit_log_persists_manual_and_sync_entries_with_before_and_after_snapshots()
    {
        using var client = CreateClient();
        var user = await AuthTestHelpers.RegisterAndSignInAsync(client, "audit_admin@example.com", "audit_admin");

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
        var now = Factory.TimeProvider.GetUtcNow();

        var t1 = Team.Create("Alajuelense", "LDA", "#C8102E", now).Value;
        var t2 = Team.Create("Saprissa", "SAP", "#5A1846", now).Value;
        db.Teams.AddRange(t1, t2);

        var comp = Competition.Create("Liga Audit", "2026", CompetitionSource.Manual, now).Value;
        comp.AddTeam(t1);
        comp.AddTeam(t2);
        var md = comp.AddNumberedMatchday();
        var match = Match.Create(comp.Id, md.Id, t1.Id, t2.Id, now.AddHours(2)).Value;

        db.Competitions.Add(comp);
        db.Matchdays.Add(md);
        db.Matches.Add(match);
        await db.SaveChangesAsync();

        var entry1 = MatchAuditLog.Record(
            match.Id,
            MatchStatus.Scheduled,
            MatchStatus.Finished,
            null,
            null,
            2,
            1,
            match.KickoffAt,
            match.KickoffAt,
            MatchChangeSource.Manual,
            user.Id,
            now.AddHours(4));

        var entry2 = MatchAuditLog.Record(
            match.Id,
            MatchStatus.Finished,
            MatchStatus.Finished,
            2,
            1,
            2,
            2,
            match.KickoffAt,
            match.KickoffAt,
            MatchChangeSource.Sync,
            null,
            now.AddHours(5));

        db.MatchAuditLogs.AddRange(entry1, entry2);
        await db.SaveChangesAsync();

        var saved = await db.MatchAuditLogs
            .AsNoTracking()
            .Where(a => a.MatchId == match.Id)
            .OrderByDescending(a => a.OccurredAt)
            .ToListAsync();

        Assert.Equal(2, saved.Count);
        Assert.Equal(MatchChangeSource.Sync, saved[0].Source);
        Assert.Null(saved[0].PerformedByUserId);
        Assert.Equal(2, saved[0].NewAwayScore);
        Assert.Equal(MatchChangeSource.Manual, saved[1].Source);
        Assert.Equal(user.Id, saved[1].PerformedByUserId);
    }
}
