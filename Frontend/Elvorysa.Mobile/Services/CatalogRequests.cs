using System.Globalization;
using Elvorysa.Contracts;

namespace Elvorysa.Mobile.Services;

public static class CatalogRequests
{
    public static string Products(ProductSearch search)
    {
        var fields = new List<(string Key, string? Value)>
        {
            ("q", search.Query), ("page", search.Page.ToString(CultureInfo.InvariantCulture)),
            ("pageSize", search.PageSize.ToString(CultureInfo.InvariantCulture)),
            ("categoryId", search.CategoryId?.ToString("D")), ("brandId", search.BrandId?.ToString("D")),
            ("minPrice", search.MinPrice?.ToString(CultureInfo.InvariantCulture)),
            ("maxPrice", search.MaxPrice?.ToString(CultureInfo.InvariantCulture)), ("sort", search.Sort)
        };
        foreach (var filter in search.Filters ?? []) fields.Add(("filters", filter));
        return "api/v1/products?" + string.Join("&", fields.Where(x => !string.IsNullOrWhiteSpace(x.Value))
            .Select(x => Uri.EscapeDataString(x.Key) + "=" + Uri.EscapeDataString(x.Value!)));
    }
}
