using Elvorysa.Contracts;
using MediatR;
namespace Elvorysa.Application.Payments;
public interface IShoppingService
{
    Task<GuestCartMergeResult> MergeGuest(Guid actor,MergeGuestCartRequest request,CancellationToken ct);
    Task<CustomerCartDto> Cart(Guid actor,CancellationToken ct);
    Task<CustomerCartDto> SetItem(Guid actor,Guid variantId,int quantity,CancellationToken ct);
    Task<IReadOnlyList<WishlistItemDto>> Wishlist(Guid actor,CancellationToken ct);
    Task<IReadOnlyList<WishlistItemDto>> SetWish(Guid actor,Guid productId,bool add,CancellationToken ct);
}
public sealed record MergeGuestCartCommand(Guid Actor,MergeGuestCartRequest Request):IRequest<GuestCartMergeResult>;
public sealed record CustomerCartQuery(Guid Actor):IRequest<CustomerCartDto>;
public sealed record SetCartItemCommand(Guid Actor,Guid VariantId,int Quantity):IRequest<CustomerCartDto>;
public sealed record CustomerWishlistQuery(Guid Actor):IRequest<IReadOnlyList<WishlistItemDto>>;
public sealed record SetWishlistCommand(Guid Actor,Guid ProductId,bool Add):IRequest<IReadOnlyList<WishlistItemDto>>;
public sealed class ShoppingHandlers(IShoppingService service):IRequestHandler<MergeGuestCartCommand,GuestCartMergeResult>,IRequestHandler<CustomerCartQuery,CustomerCartDto>,IRequestHandler<SetCartItemCommand,CustomerCartDto>,IRequestHandler<CustomerWishlistQuery,IReadOnlyList<WishlistItemDto>>,IRequestHandler<SetWishlistCommand,IReadOnlyList<WishlistItemDto>>
{
    public Task<GuestCartMergeResult> Handle(MergeGuestCartCommand x,CancellationToken ct)=>service.MergeGuest(x.Actor,x.Request,ct);
    public Task<CustomerCartDto> Handle(CustomerCartQuery x,CancellationToken ct)=>service.Cart(x.Actor,ct);
    public Task<CustomerCartDto> Handle(SetCartItemCommand x,CancellationToken ct)=>service.SetItem(x.Actor,x.VariantId,x.Quantity,ct);
    public Task<IReadOnlyList<WishlistItemDto>> Handle(CustomerWishlistQuery x,CancellationToken ct)=>service.Wishlist(x.Actor,ct);
    public Task<IReadOnlyList<WishlistItemDto>> Handle(SetWishlistCommand x,CancellationToken ct)=>service.SetWish(x.Actor,x.ProductId,x.Add,ct);
}
