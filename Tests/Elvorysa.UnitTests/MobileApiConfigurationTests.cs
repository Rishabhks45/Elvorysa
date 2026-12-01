using Elvorysa.Mobile.Configuration;
using Xunit;

namespace Elvorysa.UnitTests;

public sealed class MobileApiConfigurationTests
{
    [Fact]
    public void ReleaseRequiresHttps()
    {
        Assert.Throws<InvalidOperationException>(() => ApiConfiguration.Create("http://10.0.2.2:5081/"));
        Assert.Equal("https://api.elvorysa.com/", ApiConfiguration.Create("https://api.elvorysa.com").BaseAddress.AbsoluteUri);
    }

    [Theory]
    [InlineData("http://example.com:5081/")]
    [InlineData("http://10.0.2.2:80/")]
    [InlineData("http://10.0.2.2:5081/?secret=x")]
    public void DebugRejectsOtherCleartextOrigins(string url) =>
        Assert.Throws<InvalidOperationException>(() => ApiConfiguration.Create(url, true));

    [Fact]
    public void EmulatorResolvesLocalImages()
    {
        var api = ApiConfiguration.Create("http://10.0.2.2:5081/", true);
        Assert.Equal("http://10.0.2.2:5081/uploads/cms/a.jpg", api.ImageUrl("/uploads/cms/a.jpg"));
        Assert.Equal("http://10.0.2.2:5081/uploads/cms/a.jpg", api.ImageUrl("http://localhost:5081/uploads/cms/a.jpg"));
        Assert.Null(api.ImageUrl("http://example.com/a.jpg"));
        Assert.Null(ApiConfiguration.Create("https://api.elvorysa.com").ImageUrl("http://10.0.2.2:5081/a.jpg"));
    }
}
