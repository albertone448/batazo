using Batazo.Api.Contracts.Admin.Teams;
using Batazo.Api.Errors;
using Batazo.Domain.Competitions;
using Batazo.Infrastructure.Identity;
using Batazo.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Batazo.Api.Controllers;

[ApiController]
[Authorize(Policy = Roles.Admin)]
[Route("api/admin/teams")]
public sealed class AdminTeamsController(
    BatazoDbContext db,
    TimeProvider timeProvider) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TeamResponse>>> List(CancellationToken cancellationToken)
    {
        var teams = await db.Teams
            .AsNoTracking()
            .Where(t => t.OwnerCompetitionId == null)
            .OrderBy(t => t.IsArchived)
            .ThenBy(t => t.Name)
            .Select(t => new TeamResponse(
                t.Id,
                t.Name,
                t.Code,
                t.Color,
                t.IsArchived,
                db.Matches.Any(m => m.HomeTeamId == t.Id || m.AwayTeamId == t.Id),
                t.CrestETag == null ? null : $"/api/teams/{t.Id}/crest?v={t.CrestETag}"))
            .ToListAsync(cancellationToken);

        return Ok(teams);
    }

    [HttpPost]
    public async Task<IActionResult> Create(SaveTeamRequest request, CancellationToken cancellationToken)
    {
        var created = Team.Create(request.Name, request.Code, request.Color, timeProvider.GetUtcNow());
        if (created.IsFailure)
        {
            return created.Error!.ToProblemResult(HttpContext);
        }

        var team = created.Value;
        db.Teams.Add(team);
        await db.SaveChangesAsync(cancellationToken);

        var response = new TeamResponse(team.Id, team.Name, team.Code, team.Color, team.IsArchived, HasMatches: false);
        return Created($"/api/admin/teams/{team.Id}", response);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, SaveTeamRequest request, CancellationToken cancellationToken)
    {
        var team = await db.Teams.SingleOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (team is null)
        {
            return CompetitionErrors.TeamNotFound.ToProblemResult(HttpContext);
        }

        var previousCode = team.Code;
        var updated = team.UpdateDetails(request.Name, request.Code, request.Color);
        if (updated.IsFailure)
        {
            return updated.Error!.ToProblemResult(HttpContext);
        }

        if (!string.Equals(previousCode, team.Code, StringComparison.OrdinalIgnoreCase))
        {
            var memberships = await db.CompetitionTeams
                .Where(ct => ct.TeamId == id)
                .ToListAsync(cancellationToken);

            if (memberships.Count > 0)
            {
                var competitionIds = memberships.Select(m => m.CompetitionId).ToList();
                var hasCodeConflict = await db.CompetitionTeams
                    .AnyAsync(
                        ct => competitionIds.Contains(ct.CompetitionId)
                            && ct.TeamId != id
                            && ct.TeamCode == team.Code,
                        cancellationToken);

                if (hasCodeConflict)
                {
                    return CompetitionErrors.TeamCodeConflictInCompetition.ToProblemResult(HttpContext);
                }

                foreach (var membership in memberships)
                {
                    membership.SyncTeamCode(team.Code);
                }
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        var hasMatches = await db.Matches
            .AnyAsync(m => m.HomeTeamId == id || m.AwayTeamId == id, cancellationToken);

        return Ok(new TeamResponse(team.Id, team.Name, team.Code, team.Color, team.IsArchived, hasMatches));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteOrArchive(Guid id, CancellationToken cancellationToken)
    {
        var team = await db.Teams.SingleOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (team is null)
        {
            return CompetitionErrors.TeamNotFound.ToProblemResult(HttpContext);
        }

        var hasMatches = await db.Matches
            .AnyAsync(m => m.HomeTeamId == id || m.AwayTeamId == id, cancellationToken);

        if (hasMatches)
        {
            team.Archive();
            await db.SaveChangesAsync(cancellationToken);
            return Ok(new DeleteTeamResponse(Archived: true));
        }

        var memberships = await db.CompetitionTeams
            .Where(ct => ct.TeamId == id)
            .ToListAsync(cancellationToken);
        db.CompetitionTeams.RemoveRange(memberships);
        db.Teams.Remove(team);
        await db.SaveChangesAsync(cancellationToken);

        return Ok(new DeleteTeamResponse(Archived: false));
    }

    [HttpPost("{id:guid}/unarchive")]
    public async Task<IActionResult> Unarchive(Guid id, CancellationToken cancellationToken)
    {
        var team = await db.Teams.SingleOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (team is null)
        {
            return CompetitionErrors.TeamNotFound.ToProblemResult(HttpContext);
        }

        team.Unarchive();
        await db.SaveChangesAsync(cancellationToken);

        var hasMatches = await db.Matches
            .AnyAsync(m => m.HomeTeamId == id || m.AwayTeamId == id, cancellationToken);

        return Ok(new TeamResponse(
            team.Id,
            team.Name,
            team.Code,
            team.Color,
            team.IsArchived,
            hasMatches,
            team.CrestETag is null ? null : $"/api/teams/{team.Id}/crest?v={team.CrestETag}"));
    }

    [HttpPost("{id:guid}/crest")]
    [RequestSizeLimit(256 * 1024)]
    public async Task<IActionResult> UploadCrest(
        Guid id,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        var team = await db.Teams.SingleOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (team is null)
        {
            return CompetitionErrors.TeamNotFound.ToProblemResult(HttpContext);
        }

        if (file is null || file.Length == 0)
        {
            return TeamCrestValidator.Empty.ToProblemResult(HttpContext);
        }

        if (file.Length > TeamCrest.MaxSizeBytes)
        {
            return TeamCrestValidator.TooLarge.ToProblemResult(HttpContext);
        }

        await using var ms = new MemoryStream((int)file.Length);
        await file.CopyToAsync(ms, cancellationToken);
        var bytes = ms.ToArray();

        var now = timeProvider.GetUtcNow();
        var existing = await db.TeamCrests.SingleOrDefaultAsync(c => c.TeamId == id, cancellationToken);
        string etag;

        if (existing is null)
        {
            var created = TeamCrest.Create(id, bytes, now);
            if (created.IsFailure)
            {
                return created.Error!.ToProblemResult(HttpContext);
            }

            db.TeamCrests.Add(created.Value);
            etag = created.Value.ETag;
        }
        else
        {
            var updated = existing.Update(bytes, now);
            if (updated.IsFailure)
            {
                return updated.Error!.ToProblemResult(HttpContext);
            }

            etag = existing.ETag;
        }

        team.SetCrest(etag);
        await db.SaveChangesAsync(cancellationToken);

        return Ok(new UploadTeamCrestResponse($"/api/teams/{id}/crest?v={etag}"));
    }

    [HttpDelete("{id:guid}/crest")]
    public async Task<IActionResult> DeleteCrest(Guid id, CancellationToken cancellationToken)
    {
        var team = await db.Teams.SingleOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (team is null)
        {
            return CompetitionErrors.TeamNotFound.ToProblemResult(HttpContext);
        }

        var existing = await db.TeamCrests.SingleOrDefaultAsync(c => c.TeamId == id, cancellationToken);
        if (existing is not null)
        {
            db.TeamCrests.Remove(existing);
        }

        team.ClearCrest();
        await db.SaveChangesAsync(cancellationToken);

        return NoContent();
    }
}
