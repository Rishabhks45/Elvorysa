using Elvorysa.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;

namespace Elvorysa.Api.Controllers;
[Route("api/v1/health")]
[AllowAnonymous]
public sealed class HealthController(Elvorysa.Persistence.ElvorysaDbContext db) : ApiControllerBase
{
    [HttpGet("ready")]
    public async Task<IActionResult> Ready(CancellationToken ct)
    {
        try{return await db.Database.CanConnectAsync(ct)?Ok(new {status="Ready"}):StatusCode(503,new {status="Unavailable"});}
        catch(Exception) when(!ct.IsCancellationRequested){return StatusCode(503,new {status="Unavailable"});}
    }
    [HttpGet]
    [ProducesResponseType<ApiResponse<ApiHealth>>(StatusCodes.Status200OK)]
    public ActionResult<ApiResponse<ApiHealth>> Get() => ApiOk(new ApiHealth("Healthy", "Elvorysa.Api"));
}
