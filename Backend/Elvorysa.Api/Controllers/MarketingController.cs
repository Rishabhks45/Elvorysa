using Elvorysa.Application.Marketing;
using Elvorysa.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Elvorysa.Api.Controllers;

[Authorize(Policy=AuthPolicies.AdminOnly)]
[Route("api/v1/admin/marketing")]
public sealed class MarketingController(ISender sender):ApiControllerBase
{
    private async Task<MarketingSearch> Search(string? q,int page,int size,CancellationToken ct)
    {var s=new MarketingSearch(q,page,size);await ValidateAsync(s,ct);return s;}
    [HttpGet("coupons")]
    public async Task<ActionResult<ApiResponse<PageResult<CouponDto>>>> Coupons(string? q,int page=1,int pageSize=24,CancellationToken ct=default)=>ApiOk(await sender.Send(new CouponsQuery(await Search(q,page,pageSize,ct)),ct));
    [HttpPost("coupons")]
    [HttpPut("coupons/{id:guid}")]
    public async Task<ActionResult<ApiResponse<CouponDto>>> SaveCoupon([FromRoute] Guid? id,[FromBody] CouponInput input,CancellationToken ct)
    {await ValidateAsync(input,ct);return ApiOk(await sender.Send(new SaveCouponCommand(id,input,Actor),ct));}
    [HttpDelete("coupons/{id:guid}")]
    public async Task<IActionResult> ArchiveCoupon(Guid id,CancellationToken ct)
    {await sender.Send(new ArchiveCouponCommand(id,Actor),ct);return NoContent();}
    [HttpGet("bundles")]
    public async Task<ActionResult<ApiResponse<PageResult<BundleDto>>>> Bundles(string? q,int page=1,int pageSize=24,CancellationToken ct=default)=>ApiOk(await sender.Send(new BundlesQuery(await Search(q,page,pageSize,ct)),ct));
    [HttpPost("bundles")]
    [HttpPut("bundles/{id:guid}")]
    public async Task<ActionResult<ApiResponse<BundleDto>>> SaveBundle([FromRoute] Guid? id,[FromBody] BundleInput input,CancellationToken ct)
    {await ValidateAsync(input,ct);return ApiOk(await sender.Send(new SaveBundleCommand(id,input,Actor),ct));}
    [HttpDelete("bundles/{id:guid}")]
    public async Task<IActionResult> ArchiveBundle(Guid id,CancellationToken ct)
    {await sender.Send(new ArchiveBundleCommand(id,Actor),ct);return NoContent();}
    [HttpGet("variants")]
    public async Task<ActionResult<ApiResponse<PageResult<BundleOption>>>> Variants(string? q,int page=1,int pageSize=24,CancellationToken ct=default)=>ApiOk(await sender.Send(new BundleVariantsQuery(await Search(q,page,pageSize,ct)),ct));
    [HttpGet("reviews")]
    public async Task<ActionResult<ApiResponse<PageResult<ReviewDto>>>> Reviews(string? q,int page=1,int pageSize=24,CancellationToken ct=default)=>ApiOk(await sender.Send(new ReviewsQuery(await Search(q,page,pageSize,ct)),ct));
    [HttpPut("reviews/{id:guid}/status")]
    public async Task<IActionResult> Moderate(Guid id,[FromBody] ReviewStatusInput input,CancellationToken ct)
    {await ValidateAsync(input,ct);await sender.Send(new ModerateReviewCommand(id,input.Status,Actor),ct);return NoContent();}
    [HttpGet("abandoned-carts")]
    public async Task<ActionResult<ApiResponse<PageResult<AbandonedCartDto>>>> Carts(string? q,int page=1,int pageSize=24,CancellationToken ct=default)=>ApiOk(await sender.Send(new AbandonedCartsQuery(await Search(q,page,pageSize,ct)),ct));
}

[Route("api/v1/reviews")]
public sealed class ProductReviewsController(ISender sender):ApiControllerBase
{
    [AllowAnonymous]
    [HttpGet("{productId:guid}")]
    public async Task<ActionResult<ApiResponse<PageResult<ReviewDto>>>> List(Guid productId,int page=1,int pageSize=24,CancellationToken ct=default)
    {var s=new MarketingSearch(null,page,pageSize);await ValidateAsync(s,ct);return ApiOk(await sender.Send(new PublicReviewsQuery(productId,s),ct));}
    [Authorize(Policy=AuthPolicies.CustomerOnly)]
    [HttpPost("{productId:guid}")]
    public async Task<ActionResult<ApiResponse<ReviewDto>>> Submit(Guid productId,[FromBody]ReviewInput input,CancellationToken ct)
    {await ValidateAsync(input,ct);return ApiOk(await sender.Send(new SubmitReviewCommand(productId,input,Actor),ct));}
}

[AllowAnonymous]
[Route("api/v1/offers")]
public sealed class PublicOffersController(ISender sender):ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PublicOffersDto>>> Get(CancellationToken ct)=>ApiOk(await sender.Send(new PublicOffersQuery(),ct));
}
