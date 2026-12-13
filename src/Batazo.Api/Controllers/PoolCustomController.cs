using Batazo.Api.Contracts.Admin.Matches;
using Batazo.Api.Contracts.Pools;
using Batazo.Api.Errors;
using Batazo.Api.Security;
using Batazo.Domain.Common;
using Batazo.Domain.Competitions;
using Batazo.Infrastructure.Persistence;
using Batazo.Infrastructure.Scoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Batazo.Api.Controllers;

[ApiController]
[Authorize]
[RequirePoolAdmin]
[Route("api/pools/{poolId:guid}/custom")]
public sealed class PoolCustomController(
    BatazoDbContext db,
    MatchScoringService scoringService,
    TimeProvider timeProvider) : ControllerBase
{
    private static readonly DomainError PoolNotCustom = new(
        "pool.not-custom",
        "Solo las quinielas libres permiten administrar equipos y partidos propios.",
        DomainErrorType.Conflict);

    [HttpGet("catalog")]
    public async Task<IActionResult> GetCatalog(Guid poolId, CancellationToken cancellationToken)
    {
        var access = HttpContext.GetPoolAccess();
        var competition = await db.Competitions
            .AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == access.CompetitionId, cancellationToken);

        if (competition is null || !competition.IsCustom)
        {
            return PoolNotCustom.ToProblemResult(HttpContext);
        }

        var enrolled = await (
                from ct in db.CompetitionTeams.AsNoTracking()
                join t in db.Teams.AsNoTracking() on ct.TeamId equals t.Id
                where ct.CompetitionId == access.CompetitionId
                orderby t.Name
                select new CustomPoolTeamOptionResponse(
                    t.Id,
                    t.Name,
                    ct.TeamCode,
                    t.Color,
                    t.OwnerCompetitionId == access.CompetitionId,
                    t.CrestETag == null ? null : $"/api/teams/{t.Id}/crest?v={t.CrestETag}"))
            .ToListAsync(cancellationToken);

        var enrolledIds = enrolled.Select(t => t.Id).ToHashSet();

        var availableGlobal = await db.Teams
            .AsNoTracking()
            .Where(t => t.OwnerCompetitionId == null && !t.IsArchived && !enrolledIds.Contains(t.Id))
            .OrderBy(t => t.Name)
            .Select(t => new CustomPoolTeamOptionResponse(
                t.Id,
                t.Name,
                t.Code,
                t.Color,
                false,
                t.CrestETag == null ? null : $"/api/teams/{t.Id}/crest?v={t.CrestETag}"))
            .ToListAsync(cancellationToken);

        var rawMatchdays = await db.Matchdays
            .AsNoTracking()
            .Where(md => md.CompetitionId == access.CompetitionId)
            .OrderBy(md => md.Order)
            .ToListAsync(cancellationToken);

        var rawMatches = await db.Matches
            .AsNoTracking()
            .Where(m => m.CompetitionId == access.CompetitionId)
            .OrderBy(m => m.KickoffAt)
            .ThenBy(m => m.Id)
            .ToListAsync(cancellationToken);

        var now = timeProvider.GetUtcNow();
        var teamById = enrolled.ToDictionary(t => t.Id);
        var countsByMatchday = rawMatches.GroupBy(m => m.MatchdayId).ToDictionary(g => g.Key, g => g.Count());

        var matchdays = rawMatchdays
            .Select(md => new AdminMatchdayResponse(
                md.Id,
                md.Order,
                md.Number,
                md.Name,
                md.IsSpecial,
                countsByMatchday.GetValueOrDefault(md.Id)))
            .ToList();

        var matches = rawMatches
            .Select(m =>
            {
                teamById.TryGetValue(m.HomeTeamId, out var home);
                teamById.TryGetValue(m.AwayTeamId, out var away);
                return new AdminMatchResponse(
                    m.Id,
                    m.CompetitionId,
                    m.MatchdayId,
                    m.HomeTeamId,
                    home?.Name ?? string.Empty,
                    home?.Code ?? string.Empty,
                    home?.Color ?? "#0C2256",
                    m.AwayTeamId,
                    away?.Name ?? string.Empty,
                    away?.Code ?? string.Empty,
                    away?.Color ?? "#0C2256",
                    m.KickoffAt,
                    m.Status.ToString(),
                    m.HasStarted,
                    m.HomeScore,
                    m.AwayScore,
                    m.CanEditTeamsOrDelete(now),
                    0,
                    m.Version);
            })
            .ToList();

        return Ok(new CustomPoolCatalogResponse(enrolled, availableGlobal, matchdays, matches));
    }

    [HttpPost("teams/attach")]
    public async Task<IActionResult> AttachGlobalTeam(
        Guid poolId,
        AttachGlobalTeamRequest request,
        CancellationToken cancellationToken)
    {
        var access = HttpContext.GetPoolAccess();
        var competition = await db.Competitions
            .Include(c => c.Teams)
            .SingleOrDefaultAsync(c => c.Id == access.CompetitionId, cancellationToken);

        if (competition is null || !competition.IsCustom)
        {
            return PoolNotCustom.ToProblemResult(HttpContext);
        }

        var team = await db.Teams
            .AsNoTracking()
            .SingleOrDefaultAsync(
                t => t.Id == request.TeamId && t.OwnerCompetitionId == null && !t.IsArchived,
                cancellationToken);

        if (team is null)
        {
            return CompetitionErrors.TeamNotFound.ToProblemResult(HttpContext);
        }

        var added = competition.AddTeam(team);
        if (added.IsFailure)
        {
            return added.Error!.ToProblemResult(HttpContext);
        }

        db.CompetitionTeams.Add(added.Value);
        await db.SaveChangesAsync(cancellationToken);

        return Ok(new CustomPoolTeamOptionResponse(
            team.Id,
            team.Name,
            added.Value.TeamCode,
            team.Color,
            IsPrivate: false,
            team.CrestETag is null ? null : $"/api/teams/{team.Id}/crest?v={team.CrestETag}"));
    }

    [HttpPost("teams/create")]
    public async Task<IActionResult> CreatePrivateTeam(
        Guid poolId,
        CreatePrivateTeamRequest request,
        CancellationToken cancellationToken)
    {
        var access = HttpContext.GetPoolAccess();
        var competition = await db.Competitions
            .Include(c => c.Teams)
            .SingleOrDefaultAsync(c => c.Id == access.CompetitionId, cancellationToken);

        if (competition is null || !competition.IsCustom)
        {
            return PoolNotCustom.ToProblemResult(HttpContext);
        }

        var createdTeam = Team.Create(
            request.Name,
            request.Code,
            request.Color,
            timeProvider.GetUtcNow(),
            ownerCompetitionId: access.CompetitionId);

        if (createdTeam.IsFailure)
        {
            return createdTeam.Error!.ToProblemResult(HttpContext);
        }

        var team = createdTeam.Value;
        var added = competition.AddTeam(team);
        if (added.IsFailure)
        {
            return added.Error!.ToProblemResult(HttpContext);
        }

        db.Teams.Add(team);
        db.CompetitionTeams.Add(added.Value);
        await db.SaveChangesAsync(cancellationToken);

        return Created(
            $"/api/pools/{poolId}/custom/catalog",
            new CustomPoolTeamOptionResponse(team.Id, team.Name, added.Value.TeamCode, team.Color, IsPrivate: true));
    }

    [HttpPost("matchdays")]
    public async Task<IActionResult> CreateMatchday(
        Guid poolId,
        CreateMatchdayRequest request,
        CancellationToken cancellationToken)
    {
        var access = HttpContext.GetPoolAccess();
        var competition = await db.Competitions
            .Include(c => c.Matchdays)
            .SingleOrDefaultAsync(c => c.Id == access.CompetitionId, cancellationToken);

        if (competition is null || !competition.IsCustom)
        {
            return PoolNotCustom.ToProblemResult(HttpContext);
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

        return Created(
            $"/api/pools/{poolId}/custom/catalog",
            new AdminMatchdayResponse(matchday.Id, matchday.Order, matchday.Number, matchday.Name, matchday.IsSpecial, 0));
    }

    [HttpPost("matches")]
    public async Task<IActionResult> CreateMatch(
        Guid poolId,
        CreateMatchRequest request,
        CancellationToken cancellationToken)
    {
        var access = HttpContext.GetPoolAccess();
        var competition = await db.Competitions
            .Include(c => c.Teams)
            .Include(c => c.Matchdays)
            .SingleOrDefaultAsync(c => c.Id == access.CompetitionId, cancellationToken);

        if (competition is null || !competition.IsCustom)
        {
            return PoolNotCustom.ToProblemResult(HttpContext);
        }

        if (!competition.Matchdays.Any(md => md.Id == request.MatchdayId))
        {
            return CompetitionErrors.MatchdayNotFound.ToProblemResult(HttpContext);
        }

        if (!competition.Teams.Any(t => t.TeamId == request.HomeTeamId)
            || !competition.Teams.Any(t => t.TeamId == request.AwayTeamId))
        {
            return CompetitionErrors.TeamNotInCompetition.ToProblemResult(HttpContext);
        }

        var created = Match.Create(
            access.CompetitionId,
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

        return Created($"/api/pools/{poolId}/custom/catalog", new { match.Id });
    }

    [HttpDelete("matches/{matchId:guid}")]
    public async Task<IActionResult> DeleteMatch(
        Guid poolId,
        Guid matchId,
        CancellationToken cancellationToken)
    {
        var access = HttpContext.GetPoolAccess();
        var isCustom = await db.Competitions
            .AsNoTracking()
            .Where(c => c.Id == access.CompetitionId)
            .Select(c => c.IsCustom)
            .SingleOrDefaultAsync(cancellationToken);

        if (!isCustom)
        {
            return PoolNotCustom.ToProblemResult(HttpContext);
        }

        var match = await db.Matches
            .SingleOrDefaultAsync(m => m.Id == matchId && m.CompetitionId == access.CompetitionId, cancellationToken);

        if (match is null)
        {
            return CompetitionErrors.MatchNotFound.ToProblemResult(HttpContext);
        }

        if (!match.CanEditTeamsOrDelete(timeProvider.GetUtcNow()))
        {
            return CompetitionErrors.MatchAlreadyStarted.ToProblemResult(HttpContext);
        }

        db.Matches.Remove(match);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("matches/{matchId:guid}/result")]
    public async Task<IActionResult> SetMatchResult(
        Guid poolId,
        Guid matchId,
        SetMatchResultRequest request,
        CancellationToken cancellationToken)
    {
        var access = HttpContext.GetPoolAccess();
        var isCustom = await db.Competitions
            .AsNoTracking()
            .Where(c => c.Id == access.CompetitionId)
            .Select(c => c.IsCustom)
            .SingleOrDefaultAsync(cancellationToken);

        if (!isCustom)
        {
            return PoolNotCustom.ToProblemResult(HttpContext);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var match = await db.Matches
            .SingleOrDefaultAsync(m => m.Id == matchId && m.CompetitionId == access.CompetitionId, cancellationToken);

        if (match is null)
        {
            return CompetitionErrors.MatchNotFound.ToProblemResult(HttpContext);
        }

        if (match.Version != request.Version)
        {
            return CompetitionErrors.MatchConcurrencyConflict.ToProblemResult(HttpContext);
        }

        var prevStatus = match.Status;
        var prevHome = match.HomeScore;
        var prevAway = match.AwayScore;
        var prevKickoff = match.KickoffAt;

        var result = match.Status == MatchStatus.Finished
            ? match.CorrectScore(request.HomeScore, request.AwayScore, isManualOverride: false)
            : match.Finish(request.HomeScore, request.AwayScore, isManualOverride: false);
        if (result.IsFailure)
        {
            return result.Error!.ToProblemResult(HttpContext);
        }

        db.Entry(match).Property(m => m.Version).OriginalValue = request.Version;

        db.MatchAuditLogs.Add(MatchAuditLog.Record(
            match.Id,
            prevStatus,
            match.Status,
            prevHome,
            prevAway,
            match.HomeScore,
            match.AwayScore,
            prevKickoff,
            match.KickoffAt,
            MatchChangeSource.Manual,
            access.CurrentUserId,
            timeProvider.GetUtcNow()));

        await scoringService.RecalculateMatchAsync(match, cancellationToken);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return CompetitionErrors.MatchConcurrencyConflict.ToProblemResult(HttpContext);
        }

        await transaction.CommitAsync(cancellationToken);

        return Ok(new { match.Id, Status = match.Status.ToString(), match.HomeScore, match.AwayScore, match.Version });
    }

    [HttpPost("matches/{matchId:guid}/status")]
    public async Task<IActionResult> ChangeMatchStatus(
        Guid poolId,
        Guid matchId,
        ChangeMatchStatusRequest request,
        CancellationToken cancellationToken)
    {
        var access = HttpContext.GetPoolAccess();
        var isCustom = await db.Competitions
            .AsNoTracking()
            .Where(c => c.Id == access.CompetitionId)
            .Select(c => c.IsCustom)
            .SingleOrDefaultAsync(cancellationToken);

        if (!isCustom)
        {
            return PoolNotCustom.ToProblemResult(HttpContext);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var match = await db.Matches
            .SingleOrDefaultAsync(m => m.Id == matchId && m.CompetitionId == access.CompetitionId, cancellationToken);

        if (match is null)
        {
            return CompetitionErrors.MatchNotFound.ToProblemResult(HttpContext);
        }

        if (match.Version != request.Version)
        {
            return CompetitionErrors.MatchConcurrencyConflict.ToProblemResult(HttpContext);
        }

        var prevStatus = match.Status;
        var prevHome = match.HomeScore;
        var prevAway = match.AwayScore;
        var prevKickoff = match.KickoffAt;

        var action = (request.Action ?? string.Empty).Trim().ToLowerInvariant();
        var transition = action switch
        {
            "start" => match.Start(),
            "suspend" => match.Suspend(),
            "cancel" => match.Cancel(),
            "reschedule" when request.NewKickoffAt.HasValue => match.Reschedule(request.NewKickoffAt.Value),
            _ => Result.Failure(new DomainError("match.invalid-action", "Acción de estado no válida.", DomainErrorType.Validation)),
        };

        if (transition.IsFailure)
        {
            return transition.Error!.ToProblemResult(HttpContext);
        }

        db.Entry(match).Property(m => m.Version).OriginalValue = request.Version;

        db.MatchAuditLogs.Add(MatchAuditLog.Record(
            match.Id,
            prevStatus,
            match.Status,
            prevHome,
            prevAway,
            match.HomeScore,
            match.AwayScore,
            prevKickoff,
            match.KickoffAt,
            MatchChangeSource.Manual,
            access.CurrentUserId,
            timeProvider.GetUtcNow()));

        await scoringService.RecalculateMatchAsync(match, cancellationToken);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return CompetitionErrors.MatchConcurrencyConflict.ToProblemResult(HttpContext);
        }

        await transaction.CommitAsync(cancellationToken);

        return Ok(new { match.Id, Status = match.Status.ToString(), match.HomeScore, match.AwayScore, match.Version });
    }
}
