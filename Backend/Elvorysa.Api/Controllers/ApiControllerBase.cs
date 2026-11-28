using Elvorysa.Contracts;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Elvorysa.Api.Controllers;

[ApiController]
[Produces("application/json")]
[ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
[ProducesResponseType<ApiResponse<object>>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ApiResponse<object>>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ApiResponse<object>>(StatusCodes.Status500InternalServerError)]
public abstract class ApiControllerBase : ControllerBase
{
    protected Guid Actor => Guid.Parse(User.FindFirst("sub")!.Value);
    protected Guid SessionId => Guid.Parse(User.FindFirst("sid")!.Value);
    protected string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();
    protected bool CanChangeCost => User.IsInRole(nameof(UserRole.Admin));

    protected ActionResult<ApiResponse<T>> ApiOk<T>(T data, string message = "Success.") => Ok(ApiResponse<T>.Ok(data, message));
    protected ActionResult<ApiResponse<T>> ApiCreated<T>(string location, T data, string message = "Created successfully.") => Created(location, ApiResponse<T>.Ok(data, message));
    protected ObjectResult ApiError(int status, string message, IReadOnlyDictionary<string, string[]>? errors = null) =>
        StatusCode(status, ApiResponse<object>.Fail(message, errors));
    protected async Task ValidateAsync<T>(T input, CancellationToken ct)
    {
        var validator = HttpContext.RequestServices.GetRequiredService<IValidator<T>>();
        var result = await validator.ValidateAsync(input, ct);
        if (!result.IsValid) throw new ValidationException(result.Errors);
    }
}
