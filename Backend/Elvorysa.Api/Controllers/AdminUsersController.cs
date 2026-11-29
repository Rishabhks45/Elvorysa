using Elvorysa.Application.Auth;
using Elvorysa.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Elvorysa.Api.Controllers;

[Route("api/v1/admin")]
[Authorize(Policy = AuthPolicies.AdminOnly)]
public sealed class AdminUsersController(ISender sender) : ApiControllerBase
{
    [HttpGet("customers")]
    public async Task<ActionResult<ApiResponse<PageResult<AdminUserDto>>>> Customers([FromQuery] string? q, [FromQuery] bool? isActive, [FromQuery] int page = 1, [FromQuery] int pageSize = 24, CancellationToken ct = default)
    {
        var search = new AdminUserSearch(q, isActive, page, pageSize);
        await ValidateAsync(search, ct);
        return ApiOk(await sender.Send(new ListManagedUsersQuery(UserRole.Customer, search), ct));
    }

    [HttpGet("backoffice-users")]
    public async Task<ActionResult<ApiResponse<PageResult<AdminUserDto>>>> Backoffice([FromQuery] string? q, [FromQuery] bool? isActive, [FromQuery] int page = 1, [FromQuery] int pageSize = 24, CancellationToken ct = default)
    {
        var search = new AdminUserSearch(q, isActive, page, pageSize);
        await ValidateAsync(search, ct);
        return ApiOk(await sender.Send(new ListManagedUsersQuery(UserRole.BackofficeUser, search), ct));
    }

    [HttpPost("backoffice-users")]
    public async Task<ActionResult<ApiResponse<AdminUserDto>>> Create([FromBody] CreateBackofficeRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);
        return ApiOk(await sender.Send(new CreateBackofficeCommand(request, Actor, Ip), ct), "Backoffice user created.");
    }

    [HttpPut("customers/{id:guid}/status")]
    public async Task<IActionResult> CustomerStatus(Guid id, [FromBody] SetManagedUserStatusRequest request, CancellationToken ct)
    {
        await sender.Send(new SetManagedUserStatusCommand(id, UserRole.Customer, request.IsActive, Actor, Ip), ct);
        return NoContent();
    }

    [HttpPut("backoffice-users/{id:guid}/status")]
    public async Task<IActionResult> StaffStatus(Guid id, [FromBody] SetManagedUserStatusRequest request, CancellationToken ct)
    {
        await sender.Send(new SetManagedUserStatusCommand(id, UserRole.BackofficeUser, request.IsActive, Actor, Ip), ct);
        return NoContent();
    }

    [HttpGet("activity-logs")]
    public async Task<ActionResult<ApiResponse<PageResult<AdminActivityLogDto>>>> Activity([FromQuery] string? q, [FromQuery] Guid? userId, [FromQuery] int page = 1, [FromQuery] int pageSize = 24, CancellationToken ct = default)
    {
        var search = new ActivityLogSearch(q, userId, page, pageSize);
        await ValidateAsync(search, ct);
        return ApiOk(await sender.Send(new ListActivityLogsQuery(search), ct));
    }
}
