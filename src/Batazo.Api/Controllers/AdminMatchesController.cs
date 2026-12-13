using System.Security.Claims;
using Batazo.Api.Contracts.Admin.Matches;
using Batazo.Api.Errors;
using Batazo.Domain.Common;
using Batazo.Domain.Competitions;
using Batazo.Infrastructure.Identity;
using Batazo.Infrastructure.Persistence;
using Batazo.Infrastructure.Scoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Batazo.Api.Controllers;

[ApiController]
[Authorize(Policy = Roles.Admin)]
[Route("api/admin")]
public sealed class AdminMatchesController(
    BatazoDbContext db,
    MatchScoringService scoringService,
    TimeProvider timeProvider) : ControllerBase
{
    [HttpGet("competitions/{competitionId:guid}/matches")]
    public async Task<IActionResult> ListCompetitionMatches(
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        var competition = await db.Competitions
            .AsNoTracking()
            .Where(c => c.Id == competitionId)
            .Select(c => new AdminCompetitionInfoResponse(
                c.Id,
                c.Name,
                c.Season,
                c.Source.ToString(),
                c.IsArchived))
            .SingleOrDefaultAsync(cancellationToken);

        if (competition is null)
        {
            return CompetitionErrors.CompetitionNotFound.ToProblemResult(HttpContext);
        }

        var teams = await (
                from ct in db.CompetitionTeams.AsNoTracking()
                join t in db.Teams.AsNoTracking() on ct.TeamId equals t.Id
                where ct.CompetitionId == competitionId
                orderby t.Name
                select new AdminCompetitionTeamOptionResponse(t.Id, t.Name, ct.TeamCode, t.Color))
            .ToListAsync(cancellationToken);

        var teamById = teams.ToDictionary(t => t.Id);

        var rawMatchdays = await db.Matchdays
            .AsNoTracking()
            .Where(md => md.CompetitionId == competitionId)
            .OrderBy(md => md.Order)
            .ToListAsync(cancellationToken);

        var rawMatches = await db.Matches
            .AsNoTracking()
            .Where(m => m.CompetitionId == competitionId)
            .OrderBy(m => m.KickoffAt)
            .ThenBy(m => m.Id)
            .ToListAsync(cancellationToken);

        var now = timeProvider.GetUtcNow();
        var matchCountsByMatchday = rawMatches
            .GroupBy(m => m.MatchdayId)
            .ToDictionary(g => g.Key, g => g.Count());

        var matchdays = rawMatchdays
            .Select(md => new AdminMatchdayResponse(
                md.Id,
                md.Order,
                md.Number,
                md.Name,
                md.IsSpecial,
                matchCountsByMatchday.GetValueOrDefault(md.Id)))
            .ToList();

        var matchIds = rawMatches.Select(m => m.Id).ToList();
        var predictionCountsByMatch = matchIds.Count == 0
            ? new Dictionary<Guid, int>()
            : await db.Predictions
                .AsNoTracking()
                .Where(p => matchIds.Contains(p.MatchId))
                .GroupBy(p => p.MatchId)
                .Select(g => new { MatchId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.MatchId, x => x.Count, cancellationToken);

        var matches = rawMatches
            .Select(m => MapMatchResponse(m, teamById, now, predictionCountsByMatch.GetValueOrDefault(m.Id)))
            .ToList();

        var defaultMatchdayId = MatchdaySelector.SelectDefaultMatchdayId(
            rawMatchdays.Select(md => new MatchdaySummary(md.Id, md.Order)).ToList(),
            rawMatches.Select(m => new MatchScheduleItem(m.MatchdayId, m.KickoffAt, m.Status)).ToList(),
            now);

        return Ok(new AdminCompetitionMatchesResponse(
            competition,
            teams,
            matchdays,
            matches,
            defaultMatchdayId));
    }

    [HttpPost("competitions/{competitionId:guid}/matchdays")]
    public async Task<IActionResult> CreateMatchday(
        Guid competitionId,
        CreateMatchdayRequest request,
        CancellationToken cancellationToken)
    {
        var competition = await db.Competitions
            .Include(c => c.Matchdays)
            .SingleOrDefaultAsync(c => c.Id == competitionId, cancellationToken);

        if (competition is null)
        {
            return CompetitionErrors.CompetitionNotFound.ToProblemResult(HttpContext);
        }

        Matchday matchday;
        if (request.IsSpecial)
        {
            var created = competition.AddSpecialMatchday(request.Name ?? string.Empty);
            if (created.IsFailure)
            {
                return created.Error!.ToProblemResult(HttpContext);
            }

            matchday = created.Value;
        }
        else
        {
            matchday = competition.AddNumberedMatchday();
        }

        db.Matchdays.Add(matchday);
        await db.SaveChangesAsync(cancellationToken);

        var response = new AdminMatchdayResponse(
            matchday.Id,
            matchday.Order,
            matchday.Number,
            matchday.Name,
            matchday.IsSpecial,
            0);

        return Created($"/api/admin/competitions/{competitionId}/matches", response);
    }

    [HttpPost("competitions/{competitionId:guid}/matches")]
    public async Task<IActionResult> CreateMatch(
        Guid competitionId,
        CreateMatchRequest request,
        CancellationToken cancellationToken)
    {
        var competitionExists = await db.Competitions
            .AsNoTracking()
            .AnyAsync(c => c.Id == competitionId, cancellationToken);

        if (!competitionExists)
        {
            return CompetitionErrors.CompetitionNotFound.ToProblemResult(HttpContext);
        }

        var matchdayExists = await db.Matchdays
            .AsNoTracking()
            .AnyAsync(md => md.Id == request.MatchdayId && md.CompetitionId == competitionId, cancellationToken);

        if (!matchdayExists)
        {
            return CompetitionErrors.MatchdayNotFound.ToProblemResult(HttpContext);
        }

        var enrolledTeams = await db.CompetitionTeams
            .AsNoTracking()
            .Where(ct => ct.CompetitionId == competitionId
                && (ct.TeamId == request.HomeTeamId || ct.TeamId == request.AwayTeamId))
            .Join(
                db.Teams.AsNoTracking(),
                ct => ct.TeamId,
                t => t.Id,
                (ct, t) => new AdminCompetitionTeamOptionResponse(t.Id, t.Name, ct.TeamCode, t.Color))
            .ToDictionaryAsync(t => t.Id, cancellationToken);

        if (!enrolledTeams.ContainsKey(request.HomeTeamId) || !enrolledTeams.ContainsKey(request.AwayTeamId))
        {
            return CompetitionErrors.TeamNotInCompetition.ToProblemResult(HttpContext);
        }

        var created = Match.Create(
            competitionId,
            request.MatchdayId,
            request.HomeTeamId,
            request.AwayTeamId,
            request.KickoffAt);

        if (created.IsFailure)
        {
            return created.Error!.ToProblemResult(HttpContext);
        }

        var match = created.Value;
        db.Matches.Add(match);
        await db.SaveChangesAsync(cancellationToken);

        var response = MapMatchResponse(match, enrolledTeams, timeProvider.GetUtcNow());
        return Created($"/api/admin/matches/{match.Id}", response);
    }

    [HttpPut("matches/{id:guid}")]
    public async Task<IActionResult> UpdateMatch(
        Guid id,
        UpdateMatchRequest request,
        CancellationToken cancellationToken)
    {
        var match = await db.Matches.SingleOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (match is null)
        {
            return CompetitionErrors.MatchNotFound.ToProblemResult(HttpContext);
        }

        var matchdayExists = await db.Matchdays
            .AsNoTracking()
            .AnyAsync(md => md.Id == request.MatchdayId && md.CompetitionId == match.CompetitionId, cancellationToken);

        if (!matchdayExists)
        {
            return CompetitionErrors.MatchdayNotFound.ToProblemResult(HttpContext);
        }

        var enrolledTeams = await db.CompetitionTeams
            .AsNoTracking()
            .Where(ct => ct.CompetitionId == match.CompetitionId
                && (ct.TeamId == request.HomeTeamId || ct.TeamId == request.AwayTeamId))
            .Join(
                db.Teams.AsNoTracking(),
                ct => ct.TeamId,
                t => t.Id,
                (ct, t) => new AdminCompetitionTeamOptionResponse(t.Id, t.Name, ct.TeamCode, t.Color))
            .ToDictionaryAsync(t => t.Id, cancellationToken);

        if (!enrolledTeams.ContainsKey(request.HomeTeamId) || !enrolledTeams.ContainsKey(request.AwayTeamId))
        {
            return CompetitionErrors.TeamNotInCompetition.ToProblemResult(HttpContext);
        }

        var teamsChanged = match.HomeTeamId != request.HomeTeamId || match.AwayTeamId != request.AwayTeamId;

        var now = timeProvider.GetUtcNow();
        var updated = match.UpdateBeforeStart(
            request.MatchdayId,
            request.HomeTeamId,
            request.AwayTeamId,
            request.KickoffAt,
            now);

        if (updated.IsFailure)
        {
            return updated.Error!.ToProblemResult(HttpContext);
        }

        db.Entry(match).Property(m => m.Version).OriginalValue = request.Version;

        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            if (teamsChanged)
            {
                await db.Predictions
                    .Where(p => p.MatchId == match.Id)
                    .ExecuteDeleteAsync(cancellationToken);
            }

            await db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(cancellationToken);
            return CompetitionErrors.MatchConcurrencyConflict.ToProblemResult(HttpContext);
        }

        var remainingPredictions = teamsChanged
            ? 0
            : await db.Predictions.AsNoTracking().CountAsync(p => p.MatchId == match.Id, cancellationToken);

        var response = MapMatchResponse(match, enrolledTeams, now, remainingPredictions);
        return Ok(response);
    }

    [HttpDelete("matches/{id:guid}")]
    public async Task<IActionResult> DeleteMatch(Guid id, CancellationToken cancellationToken)
    {
        var match = await db.Matches.SingleOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (match is null)
        {
            return CompetitionErrors.MatchNotFound.ToProblemResult(HttpContext);
        }

        var canDelete = match.EnsureCanDelete(timeProvider.GetUtcNow());
        if (canDelete.IsFailure)
        {
            return canDelete.Error!.ToProblemResult(HttpContext);
        }

        db.Matches.Remove(match);
        await db.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    [HttpPost("matches/{id:guid}/result")]
    public async Task<IActionResult> SetResult(
        Guid id,
        SetMatchResultRequest request,
        CancellationToken cancellationToken)
    {
        var match = await db.Matches.SingleOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (match is null)
        {
            return CompetitionErrors.MatchNotFound.ToProblemResult(HttpContext);
        }

        var competitionSource = await db.Competitions
            .AsNoTracking()
            .Where(c => c.Id == match.CompetitionId)
            .Select(c => c.Source)
            .SingleAsync(cancellationToken);

        var previousStatus = match.Status;
        var previousHomeScore = match.HomeScore;
        var previousAwayScore = match.AwayScore;
        var previousKickoffAt = match.KickoffAt;
        var isManualOverride = competitionSource != CompetitionSource.Manual;

        var result = match.Status == MatchStatus.Finished
            ? match.CorrectScore(request.HomeScore, request.AwayScore, isManualOverride)
            : match.Finish(request.HomeScore, request.AwayScore, isManualOverride);

        if (result.IsFailure)
        {
            return result.Error!.ToProblemResult(HttpContext);
        }

        var now = timeProvider.GetUtcNow();
        var adminUserId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        db.Entry(match).Property(m => m.Version).OriginalValue = request.Version;

        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            db.MatchAuditLogs.Add(MatchAuditLog.Record(
                match.Id,
                previousStatus,
                match.Status,
                previousHomeScore,
                previousAwayScore,
                match.HomeScore,
                match.AwayScore,
                previousKickoffAt,
                match.KickoffAt,
                MatchChangeSource.Manual,
                adminUserId,
                now));

            await scoringService.RecalculateMatchAsync(match, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(cancellationToken);
            return CompetitionErrors.MatchConcurrencyConflict.ToProblemResult(HttpContext);
        }

        var teamById = await LoadMatchTeamsAsync(match, cancellationToken);
        var predictionCount = await db.Predictions
            .AsNoTracking()
            .CountAsync(p => p.MatchId == match.Id, cancellationToken);

        return Ok(MapMatchResponse(match, teamById, now, predictionCount));
    }

    [HttpPost("matches/{id:guid}/status")]
    public async Task<IActionResult> ChangeStatus(
        Guid id,
        ChangeMatchStatusRequest request,
        CancellationToken cancellationToken)
    {
        var match = await db.Matches.SingleOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (match is null)
        {
            return CompetitionErrors.MatchNotFound.ToProblemResult(HttpContext);
        }

        var previousStatus = match.Status;
        var previousHomeScore = match.HomeScore;
        var previousAwayScore = match.AwayScore;
        var previousKickoffAt = match.KickoffAt;

        Result transition;
        switch (request.Action.Trim().ToLowerInvariant())
        {
            case "start":
                transition = match.Start();
                break;
            case "suspend":
                transition = match.Suspend();
                break;
            case "cancel":
                transition = match.Cancel();
                break;
            case "reschedule":
                if (!request.NewKickoffAt.HasValue)
                {
                    return DomainError.Validation(
                        "match.kickoff-required",
                        "Debes indicar la nueva fecha y hora para reprogramar el partido.")
                        .ToProblemResult(HttpContext);
                }

                transition = match.Reschedule(request.NewKickoffAt.Value);
                break;
            default:
                return CompetitionErrors.MatchInvalidTransition.ToProblemResult(HttpContext);
        }

        if (transition.IsFailure)
        {
            return transition.Error!.ToProblemResult(HttpContext);
        }

        var now = timeProvider.GetUtcNow();
        var adminUserId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        db.Entry(match).Property(m => m.Version).OriginalValue = request.Version;

        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            db.MatchAuditLogs.Add(MatchAuditLog.Record(
                match.Id,
                previousStatus,
                match.Status,
                previousHomeScore,
                previousAwayScore,
                match.HomeScore,
                match.AwayScore,
                previousKickoffAt,
                match.KickoffAt,
                MatchChangeSource.Manual,
                adminUserId,
                now));

            await scoringService.RecalculateMatchAsync(match, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(cancellationToken);
            return CompetitionErrors.MatchConcurrencyConflict.ToProblemResult(HttpContext);
        }

        var teamById = await LoadMatchTeamsAsync(match, cancellationToken);
        var predictionCount = await db.Predictions
            .AsNoTracking()
            .CountAsync(p => p.MatchId == match.Id, cancellationToken);

        return Ok(MapMatchResponse(match, teamById, now, predictionCount));
    }

    [HttpGet("matches/{id:guid}/audit")]
    public async Task<IActionResult> ListAudit(Guid id, CancellationToken cancellationToken)
    {
        var exists = await db.Matches.AsNoTracking().AnyAsync(m => m.Id == id, cancellationToken);
        if (!exists)
        {
            return CompetitionErrors.MatchNotFound.ToProblemResult(HttpContext);
        }

        var entries = await (
                from a in db.MatchAuditLogs.AsNoTracking()
                join u in db.Users.AsNoTracking() on a.PerformedByUserId equals u.Id into users
                from u in users.DefaultIfEmpty()
                where a.MatchId == id
                orderby a.OccurredAt descending
                select new AdminMatchAuditEntryResponse(
                    a.Id,
                    a.PreviousStatus.ToString(),
                    a.NewStatus.ToString(),
                    a.PreviousHomeScore,
                    a.PreviousAwayScore,
                    a.NewHomeScore,
                    a.NewAwayScore,
                    a.PreviousKickoffAt,
                    a.NewKickoffAt,
                    a.Source.ToString(),
                    u != null ? u.UserName : null,
                    a.OccurredAt))
            .ToListAsync(cancellationToken);

        return Ok(entries);
    }

    private Task<Dictionary<Guid, AdminCompetitionTeamOptionResponse>> LoadMatchTeamsAsync(
        Match match,
        CancellationToken cancellationToken) =>
        db.CompetitionTeams
            .AsNoTracking()
            .Where(ct => ct.CompetitionId == match.CompetitionId
                && (ct.TeamId == match.HomeTeamId || ct.TeamId == match.AwayTeamId))
            .Join(
                db.Teams.AsNoTracking(),
                ct => ct.TeamId,
                t => t.Id,
                (ct, t) => new AdminCompetitionTeamOptionResponse(t.Id, t.Name, ct.TeamCode, t.Color))
            .ToDictionaryAsync(t => t.Id, cancellationToken);

    private static AdminMatchResponse MapMatchResponse(
        Match match,
        IReadOnlyDictionary<Guid, AdminCompetitionTeamOptionResponse> teamById,
        DateTimeOffset now,
        int predictionCount = 0)
    {
        teamById.TryGetValue(match.HomeTeamId, out var home);
        teamById.TryGetValue(match.AwayTeamId, out var away);

        return new AdminMatchResponse(
            match.Id,
            match.CompetitionId,
            match.MatchdayId,
            match.HomeTeamId,
            home?.Name ?? string.Empty,
            home?.Code ?? string.Empty,
            home?.Color ?? "#0C2256",
            match.AwayTeamId,
            away?.Name ?? string.Empty,
            away?.Code ?? string.Empty,
            away?.Color ?? "#0C2256",
            match.KickoffAt,
            match.Status.ToString(),
            match.HasStarted,
            match.HomeScore,
            match.AwayScore,
            match.CanEditTeamsOrDelete(now),
            predictionCount,
            match.Version);
    }
}
