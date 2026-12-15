using UniPass.Api.Contracts;
using System.Data.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniPass.Api.Data;

namespace UniPass.Api.Controllers;

[Microsoft.AspNetCore.Authorization.AllowAnonymous]
[ApiController]
[Route("api/health")]
public sealed class HealthController : ControllerBase
{
    [HttpGet("live")]
    public IActionResult Live() => Ok(new HealthResponse("alive"));

    [HttpGet("ready")]
    public async Task<IActionResult> Ready([FromServices] UniPassDbContext database, CancellationToken cancellation)
    {
        try
        {
            if (await database.Database.CanConnectAsync(cancellation)
                && !(await database.Database.GetPendingMigrationsAsync(cancellation)).Any())
                return Ok(new HealthResponse("ready"));
        }
        catch (DbException)
        {
            // Connection or migration history may become unavailable between probes.
        }
        return StatusCode(StatusCodes.Status503ServiceUnavailable, new HealthResponse("database_unavailable"));
    }
}
