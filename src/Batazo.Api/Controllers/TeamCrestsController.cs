using Batazo.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Batazo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/teams")]
public sealed class TeamCrestsController(BatazoDbContext db) : ControllerBase
{
    [HttpGet("{teamId:guid}/crest")]
    public async Task<IActionResult> GetCrest(Guid teamId, CancellationToken cancellationToken)
    {
        var crest = await db.TeamCrests
            .AsNoTracking()
            .SingleOrDefaultAsync(c => c.TeamId == teamId, cancellationToken);

        if (crest is null)
        {
            return NotFound();
        }

        var etag = $"\"{crest.ETag}\"";
        Response.Headers.ETag = etag;
        Response.Headers.CacheControl = "private, max-age=86400";

        if (string.Equals(Request.Headers.IfNoneMatch.ToString().Trim(), etag, StringComparison.Ordinal))
        {
            return StatusCode(StatusCodes.Status304NotModified);
        }

        return File(crest.Data, crest.ContentType);
    }
}
