namespace Elvorysa.Contracts;
public enum UserRole { Admin=1, BackofficeUser=2, Customer=3 }
public sealed record ApiHealth(string Status,string Service);
public sealed record CategoryDto(Guid Id,Guid? ParentId,string Name,string Slug,string? ImageUrl=null,IReadOnlyList<Guid>? AliasIds=null);
public sealed record BrandDto(Guid Id,string Name,string Slug,string? LogoUrl=null,IReadOnlyList<Guid>? AliasIds=null);
public sealed record ProductVariantDto(Guid Id,string Sku,decimal Mrp,decimal SellingPrice,int AvailableQuantity);
public sealed record ProductDto(Guid Id,string Name,string Slug,string Brand,IReadOnlyList<ProductVariantDto> Variants,string? ImageUrl=null);
public sealed record ProductSearch(string? Query=null,int Page=1,int PageSize=24,Guid? BrandId=null,Guid? CategoryId=null,decimal? MinPrice=null,decimal? MaxPrice=null,string? Sort=null,IReadOnlyList<string>? Filters=null);
public sealed record PageResult<T>(IReadOnlyList<T> Items,int TotalCount,int Page,int PageSize);

public sealed record CatalogFilterOption(string Key,string Label);
public sealed record CatalogFilterGroup(Guid AttributeId,string Name,IReadOnlyList<CatalogFilterOption> Options);
public sealed record CatalogFilterMetadata(decimal MaxPrice,IReadOnlyList<CatalogFilterGroup> Attributes);
