using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace Elvorysa.Api.Controllers;
[Route("api/v1/shopping")]
[Authorize(Policy=AuthPolicies.CustomerOnly)]
public sealed class ShoppingController(ISender sender):ApiControllerBase
{
    [HttpPost("cart/merge")]
    public async Task<ActionResult<ApiResponse<GuestCartMergeResult>>> Merge([FromBody]MergeGuestCartRequest input,CancellationToken ct)=>ApiOk(await sender.Send(new MergeGuestCartCommand(Actor,input),ct));
    [HttpGet("cart")]
    [ProducesResponseType<ApiResponse<CustomerCartDto>>(200)]
    public async Task<ActionResult<ApiResponse<CustomerCartDto>>> Cart(CancellationToken ct)=>ApiOk(await sender.Send(new CustomerCartQuery(Actor),ct));
    [HttpPut("cart/items/{variantId:guid}")]
    [ProducesResponseType<ApiResponse<CustomerCartDto>>(200)]
    public async Task<ActionResult<ApiResponse<CustomerCartDto>>> SetItem(Guid variantId,[FromBody]SetCartItemRequest input,CancellationToken ct)=>ApiOk(await sender.Send(new SetCartItemCommand(Actor,variantId,input.Quantity),ct));
    [HttpGet("wishlist")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<WishlistItemDto>>>(200)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<WishlistItemDto>>>> Wishlist(CancellationToken ct)=>ApiOk(await sender.Send(new CustomerWishlistQuery(Actor),ct));
    [HttpPut("wishlist/{productId:guid}")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<WishlistItemDto>>>(200)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<WishlistItemDto>>>> AddWish(Guid productId,CancellationToken ct)=>ApiOk(await sender.Send(new SetWishlistCommand(Actor,productId,true),ct));
    [HttpDelete("wishlist/{productId:guid}")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<WishlistItemDto>>>(200)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<WishlistItemDto>>>> RemoveWish(Guid productId,CancellationToken ct)=>ApiOk(await sender.Send(new SetWishlistCommand(Actor,productId,false),ct));
}
