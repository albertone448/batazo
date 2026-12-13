using Batazo.Api.Contracts.Pools;
using Batazo.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Batazo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/competitions")]
public sealed class CompetitionsController(BatazoDbContext db) : ControllerBase
{
    [HttpGet("active")]
    public async Task<ActionResult<IReadOnlyList<ActiveCompetitionOptionResponse>>> ListActive(
        CancellationToken cancellationToken)
    {
        var items = await db.Competitions
            .AsNoTracking()
            .Where(c => !c.IsArchived && !c.IsCustom)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new ActiveCompetitionOptionResponse(c.Id, c.Name, c.Season))
            .ToListAsync(cancellationToken);

        return Ok(items);
    }
}
