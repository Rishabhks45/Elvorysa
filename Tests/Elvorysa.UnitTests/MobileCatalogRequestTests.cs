using Elvorysa.Contracts;
using Elvorysa.Mobile.Services;
using Xunit;

namespace Elvorysa.UnitTests;

public sealed class MobileCatalogRequestTests
{
    [Fact]
    public void SearchEncodesRepeatedFiltersAndSpecialCharacters()
    {
        var id = Guid.NewGuid();
        var result = CatalogRequests.Products(new ProductSearch("a & b", Page: 2, PageSize: 20, CategoryId: id,
            MinPrice: 12.50m, Sort: "low", Filters: ["a:t:cream & oil", "b:b:1"]));
        Assert.Contains("q=a%20%26%20b", result);
        Assert.Contains("page=2", result);
        Assert.Contains("categoryId=" + id.ToString("D"), result);
        Assert.Contains("minPrice=12.50", result);
        Assert.Contains("sort=low", result);
        Assert.Contains("filters=a%3At%3Acream%20%26%20oil&filters=b%3Ab%3A1", result);
        Assert.DoesNotContain("brandId=", result);
    }
}
