using Elvorysa.Application.Auth;
using Elvorysa.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Elvorysa.Api.Controllers;

[Route("api/v1/customer/account")]
[Authorize(Policy = AuthPolicies.CustomerOnly)]
public sealed class CustomerAccountController(ISender sender) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<CustomerAccountDto>>> Get(CancellationToken ct) =>
        ApiOk(await sender.Send(new GetCustomerAccountQuery(Actor), ct));

    [HttpPut]
    public async Task<ActionResult<ApiResponse<CustomerAccountDto>>> Update(UpdateProfileRequest input, CancellationToken ct) =>
        ApiOk(await sender.Send(new UpdateCustomerProfileCommand(Actor, input), ct));

    [HttpGet("avatar")]
    [Produces("image/png")]
    public async Task<IActionResult> Avatar(CancellationToken ct)
    {
        Response.Headers.CacheControl = "private,no-store";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        var bytes = await sender.Send(new GetCustomerAvatarQuery(Actor), ct);
        return bytes is null ? NotFound() : File(bytes, "image/png");
    }

    [HttpPut("avatar")]
    [RequestSizeLimit(1500000)]
    [EnableRateLimiting(Elvorysa.Api.Auth.AuthSetup.PublicAuthLimit)]
    public async Task<ActionResult<ApiResponse<CustomerAccountDto>>> Upload(AvatarUploadRequest input, CancellationToken ct) =>
        ApiOk(await sender.Send(new SaveCustomerAvatarCommand(Actor, input.Png), ct));

    [HttpDelete("avatar")]
    public async Task<ActionResult<ApiResponse<CustomerAccountDto>>> DeleteAvatar(CancellationToken ct) =>
        ApiOk(await sender.Send(new RemoveCustomerAvatarCommand(Actor), ct));

    [HttpGet("addresses")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AddressDto>>>> Addresses(CancellationToken ct) =>
        ApiOk(await sender.Send(new ListCustomerAddressesQuery(Actor), ct));

    [HttpPost("addresses")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AddressDto>>>> Add(AddressInput input, CancellationToken ct) =>
        ApiOk(await sender.Send(new SaveCustomerAddressCommand(Actor, null, input), ct));

    [HttpPut("addresses/{id:guid}")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AddressDto>>>> Edit(Guid id, AddressInput input, CancellationToken ct) =>
        ApiOk(await sender.Send(new SaveCustomerAddressCommand(Actor, id, input), ct));

    [HttpDelete("addresses/{id:guid}")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AddressDto>>>> Remove(Guid id, CancellationToken ct) =>
        ApiOk(await sender.Send(new RemoveCustomerAddressCommand(Actor, id), ct));

    [HttpPut("addresses/{id:guid}/default")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AddressDto>>>> Default(Guid id, CancellationToken ct) =>
        ApiOk(await sender.Send(new SetDefaultCustomerAddressCommand(Actor, id), ct));
}
