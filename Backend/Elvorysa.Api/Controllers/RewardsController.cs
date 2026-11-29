using Elvorysa.Application.Rewards;
using Elvorysa.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Elvorysa.Api.Controllers;
[Authorize(Policy=AuthPolicies.CustomerOnly)]
[Route("api/v1/customer/rewards")]
public sealed class CustomerRewardsController(ISender sender):ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<CustomerRewardsDto>>> Balance(CancellationToken ct)=>ApiOk(await sender.Send(new RewardsBalanceQuery(Actor),ct));
    [HttpGet("history")]
    public async Task<ActionResult<ApiResponse<PageResult<RewardHistoryDto>>>> History(int page=1,int pageSize=24,CancellationToken ct=default)
    {var s=new RewardsSearch(null,page,pageSize);await ValidateAsync(s,ct);return ApiOk(await sender.Send(new RewardsHistoryQuery(Actor,s),ct));}
}
[Authorize(Policy=AuthPolicies.AdminOnly)]
[Route("api/v1/admin/rewards")]
public sealed class AdminRewardsController(ISender sender):ApiControllerBase
{
    [HttpGet("capabilities")]
    public async Task<ActionResult<ApiResponse<RewardsAdminCapabilities>>> Capabilities(CancellationToken ct)=>ApiOk(await sender.Send(new RewardsAdminCapabilitiesQuery(),ct));
    [HttpPost("wallet/adjust")]
    public async Task<ActionResult<ApiResponse<LoyaltyCustomerDto>>> Wallet([FromBody] WalletAdjustmentRequest input,CancellationToken ct)
    {await ValidateAsync(input,ct);return ApiOk(await sender.Send(new AdjustWalletCommand(input,Actor),ct));}
    [HttpPost("gift-cards/issue")]
    [ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<ActionResult<ApiResponse<IssuedGiftCardDto>>> Issue([FromBody] IssueGiftCardRequest input,CancellationToken ct)
    {await ValidateAsync(input,ct);return ApiOk(await sender.Send(new IssueGiftCardCommand(input,Actor),ct));}
    [HttpGet("loyalty")]
    public async Task<ActionResult<ApiResponse<PageResult<LoyaltyCustomerDto>>>> Loyalty(string? q,int page=1,int pageSize=24,CancellationToken ct=default)
    {var s=new RewardsSearch(q,page,pageSize);await ValidateAsync(s,ct);return ApiOk(await sender.Send(new LoyaltyCustomersQuery(s),ct));}
    [HttpPost("loyalty/adjust")]
    public async Task<ActionResult<ApiResponse<LoyaltyCustomerDto>>> Adjust([FromBody]LoyaltyAdjustmentRequest input,CancellationToken ct)
    {await ValidateAsync(input,ct);return ApiOk(await sender.Send(new AdjustLoyaltyCommand(input,Actor),ct));}
    [HttpGet("gift-cards")]
    public async Task<ActionResult<ApiResponse<PageResult<GiftCardAdminDto>>>> Gifts(string? q,int page=1,int pageSize=24,CancellationToken ct=default)
    {var s=new RewardsSearch(q,page,pageSize);await ValidateAsync(s,ct);return ApiOk(await sender.Send(new GiftCardsQuery(s),ct));}
    [HttpGet("gift-cards/{id:guid}/history")]
    public async Task<ActionResult<ApiResponse<PageResult<RewardHistoryDto>>>> GiftHistory(Guid id,int page=1,int pageSize=24,CancellationToken ct=default)
    {var s=new RewardsSearch(null,page,pageSize);await ValidateAsync(s,ct);return ApiOk(await sender.Send(new GiftHistoryQuery(id,s),ct));}
}
