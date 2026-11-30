namespace Elvorysa.Contracts;

public sealed record CmsSearch(string? Query = null, int Page = 1, int PageSize = 24);
public sealed record CmsOption(Guid Id, string Name, string? ImageUrl = null, string? Slug = null);
public sealed record CmsOptionLookup(Guid[] ItemIds);
public static class CmsSectionTypes
{
    public static string Normalize(string? type)=>(type??"").Trim().ToLowerInvariant() switch
    {
        "category"=>"categories","product"=>"products","brand"=>"brands","collection"=>"collections",
        "banner" or "banners"=>"hero",var value=>value
    };
    public static bool IsSupported(string type)=>type is "hero" or "products" or "categories" or "brands" or "collections";
}
public sealed record CmsMediaDto(Guid Id, string Name, string Url, long SizeBytes, DateTimeOffset CreatedAt);
public sealed class CmsMediaUpload
{
    public string Name { get; set; } = "";
    public byte[] Content { get; set; } = [];
}
public sealed record CmsBannerDto(Guid Id, string Title, string? Subtitle, string DesktopImageUrl, string? MobileImageUrl, string? RedirectUrl, DateTimeOffset? StartsAt, DateTimeOffset? ExpiresAt, bool IsActive);
public sealed class CmsBannerInput
{
    public string Title { get; set; } = "";
    public string? Subtitle { get; set; }
    public string DesktopImageUrl { get; set; } = "";
    public string? MobileImageUrl { get; set; }
    public string? RedirectUrl { get; set; }
    public DateTimeOffset? StartsAt { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public bool IsActive { get; set; } = true;
}
public sealed record CmsCollectionDto(Guid Id, string Name, string Slug, string? Description, string? ImageUrl, int DisplayOrder, bool IsActive, Guid[] ProductIds);
public sealed class CmsCollectionInput
{
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public Guid[] ProductIds { get; set; } = [];
}
public sealed record CmsSectionDto(Guid Id, string Type, string Title, string? Subtitle, int DisplayOrder, bool IsActive, Guid[] ItemIds);
public sealed class CmsSectionInput
{
    public string Type { get; set; } = "products";
    public string Title { get; set; } = "";
    public string? Subtitle { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public Guid[] ItemIds { get; set; } = [];
}
public sealed record CmsPublicSection(string Type, string Title, string? Subtitle, ProductDto[] Products, CmsOption[] Links, CmsBannerDto[] Banners);
public sealed record CmsHomepage(bool Configured, CmsPublicSection[] Sections);
public sealed record CmsPublicCollection(string Name, string Slug, string? Description, string? ImageUrl, ProductDto[] Products);
