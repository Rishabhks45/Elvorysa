using Elvorysa.Api.Account;
using Elvorysa.Application.Auth;
using Elvorysa.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace Elvorysa.Api.Controllers;

[Route("api/v1/customer/account")]
[Authorize(Policy=AuthPolicies.CustomerOnly)]
public sealed class CustomerAccountController(ICustomerAccount account,AvatarStore avatars):ApiControllerBase
{
    [HttpGet]public async Task<ActionResult<ApiResponse<CustomerAccountDto>>> Get(CancellationToken ct)=>ApiOk(new CustomerAccountDto(await account.Profile(Actor,ct),avatars.Exists(Actor)));
    [HttpPut]public async Task<ActionResult<ApiResponse<CustomerAccountDto>>> Update(UpdateProfileRequest input,CancellationToken ct)=>ApiOk(new CustomerAccountDto(await account.Update(Actor,input,ct),avatars.Exists(Actor)));
    [HttpGet("avatar")][Produces("image/png")]
    public async Task<IActionResult> Avatar(CancellationToken ct)
    {
        Response.Headers.CacheControl="private,no-store";Response.Headers["X-Content-Type-Options"]="nosniff";
        var bytes=await avatars.Read(Actor,ct);return bytes is null?NotFound():File(bytes,"image/png");
    }
    [HttpPut("avatar")][RequestSizeLimit(1500000)][EnableRateLimiting(Elvorysa.Api.Auth.AuthSetup.PublicAuthLimit)]
    public async Task<ActionResult<ApiResponse<CustomerAccountDto>>> Upload(AvatarUploadRequest input,CancellationToken ct)
    {var profile=await account.Profile(Actor,ct);await avatars.Save(Actor,input.Png,ct);return ApiOk(new CustomerAccountDto(profile,true));}
    [HttpDelete("avatar")]public async Task<ActionResult<ApiResponse<CustomerAccountDto>>> DeleteAvatar(CancellationToken ct)
    {var profile=await account.Profile(Actor,ct);if(avatars.Exists(Actor))avatars.Remove(Actor);return ApiOk(new CustomerAccountDto(profile,false));}
    [HttpGet("addresses")]public async Task<ActionResult<ApiResponse<IReadOnlyList<AddressDto>>>> Addresses(CancellationToken ct)=>ApiOk(await account.Addresses(Actor,ct));
    [HttpPost("addresses")]public async Task<ActionResult<ApiResponse<IReadOnlyList<AddressDto>>>> Add(AddressInput input,CancellationToken ct)=>ApiOk(await account.SaveAddress(Actor,null,input,ct));
    [HttpPut("addresses/{id:guid}")]public async Task<ActionResult<ApiResponse<IReadOnlyList<AddressDto>>>> Edit(Guid id,AddressInput input,CancellationToken ct)=>ApiOk(await account.SaveAddress(Actor,id,input,ct));
    [HttpDelete("addresses/{id:guid}")]public async Task<ActionResult<ApiResponse<IReadOnlyList<AddressDto>>>> Remove(Guid id,CancellationToken ct)=>ApiOk(await account.RemoveAddress(Actor,id,ct));
    [HttpPut("addresses/{id:guid}/default")]public async Task<ActionResult<ApiResponse<IReadOnlyList<AddressDto>>>> Default(Guid id,CancellationToken ct)=>ApiOk(await account.DefaultAddress(Actor,id,ct));
}
