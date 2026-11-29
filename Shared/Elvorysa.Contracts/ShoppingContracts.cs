namespace Elvorysa.Contracts;
public sealed record SetCartItemRequest(int Quantity);
public sealed record CartLineDto(Guid VariantId,Guid ProductId,string Name,string Slug,string Sku,decimal? UnitPrice,int Quantity,int AvailableQuantity,bool IsAvailable,string? ImageUrl=null,string? Brand=null);
public sealed record CustomerCartDto(Guid? Id,IReadOnlyList<CartLineDto> Items,decimal Subtotal);
public sealed record WishlistItemDto(Guid ProductId,string Name,string Slug,string Brand,bool IsAvailable,string? ImageUrl=null,IReadOnlyList<ProductVariantDto>? Variants=null,IReadOnlyList<Guid>? CategoryIds=null);

public sealed record MergeGuestCartRequest(CheckoutLine[] Items);
public sealed record GuestCartMergeResult(CustomerCartDto Cart,Guid[] SkippedVariants);
