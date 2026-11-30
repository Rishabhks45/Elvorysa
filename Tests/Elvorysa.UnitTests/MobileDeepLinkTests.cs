using Elvorysa.Mobile.Configuration;
using Xunit;

namespace Elvorysa.UnitTests;

public sealed class MobileDeepLinkTests
{
    [Theory]
    [InlineData("elvorysa://product/rose-lipstick", "/product/rose-lipstick")]
    [InlineData("elvorysa://collections/skin-care", "/collections/skin-care")]
    [InlineData("https://elvorysa.com/product/rose-lipstick", "/product/rose-lipstick")]
    [InlineData("https://elvorysa.com/collections/skin-care", "/collections/skin-care")]
    public void PublicCatalogRoutesAreAllowed(string raw, string expected) => Assert.Equal(expected, DeepLinks.Route(raw));

    [Theory]
    [InlineData(null)]
    [InlineData("https://elvorysa.com/checkout")]
    [InlineData("https://elvorysa.com/account/orders")]
    [InlineData("https://evil.example/product/rose-lipstick")]
    [InlineData("https://elvorysa.com.evil.example/product/rose-lipstick")]
    [InlineData("https://elvorysa.com/product/../rose-lipstick")]
    [InlineData("https://elvorysa.com/product/rose-lipstick?token=x")]
    [InlineData("http://elvorysa.com/product/rose-lipstick")]
    [InlineData("elvorysa://checkout/order")]
    [InlineData("elvorysa://account/profile")]
    [InlineData("elvorysa://product/rose-lipstick?token=x")]
    [InlineData("elvorysa://product/rose-lipstick#callback")]
    [InlineData("elvorysa://product/../rose-lipstick")]
    [InlineData("elvorysa://product/%2faccount")]
    [InlineData("elvorysa://user@product/rose-lipstick")]
    [InlineData("elvorysa://product:443/rose-lipstick")]
    [InlineData("elvorysa://product//rose-lipstick")]
    public void OtherRoutesAndMalformedLinksAreRejected(string? raw) => Assert.Null(DeepLinks.Route(raw));
}
