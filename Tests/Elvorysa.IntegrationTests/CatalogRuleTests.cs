using Elvorysa.Application.Catalog;
using Elvorysa.Contracts;
using Xunit;
namespace Elvorysa.IntegrationTests;

public sealed class CatalogRuleTests
{
    [Fact]
    public void GeneratesCartesianProductAndStableCombinationKeys()
    {
        var a = Guid.NewGuid(); var b = Guid.NewGuid();
        var axes = new[] { new VariantAxisInput(a, new[] { Guid.NewGuid(), Guid.NewGuid() }), new VariantAxisInput(b, new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() }) };
        var result = CatalogRules.Generate(axes);
        Assert.Equal(6, result.Count);
        Assert.Equal(6, result.Select(x => x.CombinationKey).Distinct().Count());
        Assert.All(result, x => Assert.Equal(x.CombinationKey, CatalogRules.CombinationKey(x.Options.Reverse())));
    }
    [Fact] public void DefaultVariantIsGeneratedWithoutAxes() => Assert.Equal("DEFAULT", Assert.Single(CatalogRules.Generate(Array.Empty<VariantAxisInput>())).CombinationKey);
    [Fact]
    public void RejectsTooManyCombinations()
    {
        var axes = new[] { new VariantAxisInput(Guid.NewGuid(), Enumerable.Range(0, 15).Select(_ => Guid.NewGuid()).ToArray()), new VariantAxisInput(Guid.NewGuid(), Enumerable.Range(0, 15).Select(_ => Guid.NewGuid()).ToArray()) };
        Assert.Throws<CatalogException>(() => CatalogRules.Generate(axes));
    }
    [Fact]
    public void RejectsDuplicateAxes()
    {
        var a = Guid.NewGuid();
        var options = new[] { new VariantOptionInput(a, Guid.NewGuid()), new VariantOptionInput(a, Guid.NewGuid()) };
        Assert.Throws<CatalogException>(() => CatalogRules.CombinationKey(options));
    }
    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("http://example.com/image.png")]
    [InlineData("https://user:password@example.com/image.png")]
    [InlineData("/uploads/catalog-demo/serum.svg")]
    [InlineData("/uploads/products/../secret/1.webp")]
    [InlineData("/uploads/products/serum/5.webp")]
    [InlineData("/uploads/products/serum/1.png")]
    public void RejectsUnsafeImageUrls(string url) => Assert.Throws<CatalogException>(() => CatalogRules.ImageUrl(url));
    [Fact]
    public void AcceptsBundledProductImageUrls()
    {
        Assert.Equal("/uploads/products/vitamin-c-brightening-serum/1.webp", CatalogRules.ImageUrl("/uploads/products/vitamin-c-brightening-serum/1.webp"));
        Assert.Equal("https://cdn.example.com/product.webp", CatalogRules.ImageUrl("https://cdn.example.com/product.webp"));
    }
    [Fact] public void NormalizesSkuAndSlug()
    {
        Assert.Equal("ABC-1", CatalogRules.Sku(" abc-1 "));
        Assert.Equal("rose-lipstick", CatalogRules.Slug("Rose-Lipstick", 220));
    }
    [Fact] public void RejectsFractionalPaiseAndNegativeAmounts()
    {
        Assert.False(CatalogRules.Money(1.001m));
        Assert.False(CatalogRules.Money(-1m));
        Assert.True(CatalogRules.Money(1.01m));
    }
    [Fact]
    public async Task RejectsEmptyVariantList()
    {
        var category = Guid.NewGuid();
        var input = new ProductInput("Product", "product", Guid.NewGuid(), "", category, new[] {category}, Array.Empty<SpecificationInput>(), Array.Empty<VariantInput>(), Array.Empty<ProductImageInput>());
        Assert.False((await new ProductInputValidator().ValidateAsync(input)).IsValid);
    }
}
