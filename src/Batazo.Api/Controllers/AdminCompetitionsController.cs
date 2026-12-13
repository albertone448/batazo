using Batazo.Api.Contracts.Admin.Competitions;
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
[Route("api/admin/competitions")]
public sealed class AdminCompetitionsController(
    BatazoDbContext db,
    TimeProvider timeProvider) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CompetitionSummaryResponse>>> List(
        CancellationToken cancellationToken)
    {
        var items = await db.Competitions
            .AsNoTracking()
            .Where(c => !c.IsCustom)
            .OrderBy(c => c.IsArchived)
            .ThenByDescending(c => c.CreatedAt)
            .Select(c => new CompetitionSummaryResponse(
                c.Id,
                c.Name,
                c.Season,
                c.Source.ToString(),
                c.IsArchived,
                c.Teams.Count,
                c.Matchdays.Count,
                db.Matches.Count(m => m.CompetitionId == c.Id)))
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var detail = await LoadDetailAsync(id, cancellationToken);
        if (detail is null)
        {
            return CompetitionErrors.CompetitionNotFound.ToProblemResult(HttpContext);
        }

        return Ok(detail);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        SaveCompetitionRequest request,
        CancellationToken cancellationToken)
    {
        var created = Competition.Create(
            request.Name,
            request.Season,
            CompetitionSource.Manual,
            timeProvider.GetUtcNow());

        if (created.IsFailure)
        {
            return created.Error!.ToProblemResult(HttpContext);
        }

        var competition = created.Value;
        db.Competitions.Add(competition);
        await db.SaveChangesAsync(cancellationToken);

        var detail = new CompetitionDetailResponse(
            competition.Id,
            competition.Name,
            competition.Season,
            competition.Source.ToString(),
            competition.IsArchived,
            []);

        return Created($"/api/admin/competitions/{competition.Id}", detail);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        SaveCompetitionRequest request,
        CancellationToken cancellationToken)
    {
        var competition = await db.Competitions.SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (competition is null)
        {
            return CompetitionErrors.CompetitionNotFound.ToProblemResult(HttpContext);
        }

        var updated = competition.UpdateDetails(request.Name, request.Season);
        if (updated.IsFailure)
        {
            return updated.Error!.ToProblemResult(HttpContext);
        }

        await db.SaveChangesAsync(cancellationToken);

        var detail = await LoadDetailAsync(id, cancellationToken);
        return Ok(detail);
    }

    [HttpPost("{id:guid}/teams")]
    public async Task<IActionResult> AddTeam(
        Guid id,
        AddCompetitionTeamRequest request,
        CancellationToken cancellationToken)
    {
        var competition = await db.Competitions
            .Include(c => c.Teams)
            .SingleOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (competition is null)
        {
            return CompetitionErrors.CompetitionNotFound.ToProblemResult(HttpContext);
        }

        var team = await db.Teams.SingleOrDefaultAsync(t => t.Id == request.TeamId, cancellationToken);
        if (team is null)
        {
            return CompetitionErrors.TeamNotFound.ToProblemResult(HttpContext);
        }

        var added = competition.AddTeam(team);
        if (added.IsFailure)
        {
            return added.Error!.ToProblemResult(HttpContext);
        }

        await db.SaveChangesAsync(cancellationToken);

        var detail = await LoadDetailAsync(id, cancellationToken);
        return Ok(detail);
    }

    [HttpDelete("{id:guid}/teams/{teamId:guid}")]
    public async Task<IActionResult> RemoveTeam(
        Guid id,
        Guid teamId,
        CancellationToken cancellationToken)
    {
        var competition = await db.Competitions
            .Include(c => c.Teams)
            .SingleOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (competition is null)
        {
            return CompetitionErrors.CompetitionNotFound.ToProblemResult(HttpContext);
        }

        var hasMatches = await db.Matches.AnyAsync(
            m => m.CompetitionId == id && (m.HomeTeamId == teamId || m.AwayTeamId == teamId),
            cancellationToken);

        var removed = competition.RemoveTeam(teamId, hasMatches);
        if (removed.IsFailure)
        {
            return removed.Error!.ToProblemResult(HttpContext);
        }

        await db.SaveChangesAsync(cancellationToken);

        var detail = await LoadDetailAsync(id, cancellationToken);
        return Ok(detail);
    }

    [HttpPost("{id:guid}/archive")]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        var competition = await db.Competitions.SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (competition is null)
        {
            return CompetitionErrors.CompetitionNotFound.ToProblemResult(HttpContext);
        }

        competition.Archive();
        await db.SaveChangesAsync(cancellationToken);

        var detail = await LoadDetailAsync(id, cancellationToken);
        return Ok(detail);
    }

    [HttpPost("{id:guid}/unarchive")]
    public async Task<IActionResult> Unarchive(Guid id, CancellationToken cancellationToken)
    {
        var competition = await db.Competitions.SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (competition is null)
        {
            return CompetitionErrors.CompetitionNotFound.ToProblemResult(HttpContext);
        }

        competition.Unarchive();
        await db.SaveChangesAsync(cancellationToken);

        var detail = await LoadDetailAsync(id, cancellationToken);
        return Ok(detail);
    }

    private Task<CompetitionDetailResponse?> LoadDetailAsync(Guid id, CancellationToken cancellationToken) =>
        db.Competitions
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CompetitionDetailResponse(
                c.Id,
                c.Name,
                c.Season,
                c.Source.ToString(),
                c.IsArchived,
                c.Teams
                    .OrderBy(ct => ct.Team.Name)
                    .Select(ct => new CompetitionTeamResponse(
                        ct.TeamId,
                        ct.Team.Name,
                        ct.Team.Code,
                        ct.Team.Color,
                        db.Matches.Any(m =>
                            m.CompetitionId == c.Id
                            && (m.HomeTeamId == ct.TeamId || m.AwayTeamId == ct.TeamId))))
                    .ToList()))
            .SingleOrDefaultAsync(cancellationToken);
}
