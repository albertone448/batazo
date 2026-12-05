using Batazo.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Batazo.Api.Controllers;

[ApiController]
[Authorize(Policy = Roles.Admin)]
[Route("api/admin")]
public sealed class AdminController : ControllerBase
{
    [HttpGet("status")]
    public IActionResult Status() => Ok(new { status = "ok" });
}
