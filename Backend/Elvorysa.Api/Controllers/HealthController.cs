using Elvorysa.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;

namespace Elvorysa.Api.Controllers;
[Route("api/v1/health")]
[AllowAnonymous]
public sealed class HealthController : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<ApiHealth>>(StatusCodes.Status200OK)]
    public ActionResult<ApiResponse<ApiHealth>> Get() => ApiOk(new ApiHealth("Healthy", "Elvorysa.Api"));
}
