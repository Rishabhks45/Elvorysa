namespace Elvorysa.Contracts;

public sealed record MarketingSearch(string? Query=null,int Page=1,int PageSize=24);
public sealed record CouponDto(Guid Id,string Code,string DiscountType,decimal DiscountValue,decimal MinOrder,decimal? MaxDiscount,int? UsageLimit,int? PerUserLimit,DateTimeOffset? StartsAt,DateTimeOffset? ExpiresAt,bool IsActive,int UsageCount,bool Automatic=false,int MinQuantity=1,int? BuyQuantity=null,int? GetQuantity=null,Guid[]? ProductIds=null,Guid[]? CategoryIds=null);
public sealed class CouponInput
{
    public string Code{get;set;}="";
    public bool Automatic{get;set;}
    public int MinQuantity{get;set;}=1;
    public int? BuyQuantity{get;set;}
    public int? GetQuantity{get;set;}
    public Guid[] ProductIds{get;set;}=[];
    public Guid[] CategoryIds{get;set;}=[];
    public string DiscountType{get;set;}="Percentage";
    public decimal DiscountValue{get;set;}
    public decimal MinOrder{get;set;}
    public decimal? MaxDiscount{get;set;}
    public int? UsageLimit{get;set;}
    public int? PerUserLimit{get;set;}
    public DateTimeOffset? StartsAt{get;set;}
    public DateTimeOffset? ExpiresAt{get;set;}
    public bool IsActive{get;set;}
}
public sealed record BundleItemInput(Guid VariantId,int Quantity);
public sealed record BundleOption(Guid Id,string Name);
public sealed record BundleDto(Guid Id,Guid ProductId,string ProductName,string Name,bool IsActive,BundleItemInput[] Items,decimal? BundlePrice=null,decimal? ComponentSubtotal=null,int Capacity=0);
public sealed class BundleInput
{
    public Guid ProductId{get;set;}
    public string Name{get;set;}="";
    public BundleItemInput[] Items{get;set;}=[];
    public decimal? BundlePrice{get;set;}
    public bool IsActive{get;set;}
}
public sealed record ReviewDto(Guid Id,Guid ProductId,string ProductName,int Rating,string? Title,string? Comment,string Status,DateTimeOffset CreatedAt);
public sealed record ReviewInput(int Rating,string? Title,string? Comment);
public sealed record ReviewStatusInput(string Status);
public sealed record AbandonedCartDto(Guid Id,Guid? UserId,string? CustomerName,int LineCount,int Units,decimal CurrentSubtotal,DateTimeOffset LastActivity,string Status);

public sealed record PublicOfferDto(string Code,string DiscountType,decimal DiscountValue,int MinQuantity,decimal MinOrder,decimal? MaxDiscount,int? BuyQuantity,int? GetQuantity,bool Scoped,DateTimeOffset? ExpiresAt);
public sealed record PublicBundleDto(Guid Id,string Name,decimal Price,int Capacity,string[] Components);
public sealed record PublicOffersDto(PublicOfferDto[] Offers,PublicBundleDto[] Bundles);
