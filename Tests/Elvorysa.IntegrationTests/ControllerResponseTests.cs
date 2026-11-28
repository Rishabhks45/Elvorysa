using System.Net;
using System.Net.Http.Json;
using Elvorysa.Contracts;
using Xunit;

namespace Elvorysa.IntegrationTests;

public sealed class ControllerResponseTests(AuthTestFactory factory) : IClassFixture<AuthTestFactory>
{
    [Fact]
    public async Task HealthReturnsTypedEnvelope()
    {
        using var client = factory.CreateClient();
        var result = await client.GetFromJsonAsync<ApiResponse<ApiHealth>>("/api/v1/health");
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal("Healthy", result.Data!.Status);
    }

    [Fact]
    public async Task LoginValidationReturnsStandardError()
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest("bad", ""));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.NotNull(result.Errors);
        Assert.Null(result.Data);
    }

    [Fact]
    public async Task UnauthorizedReturnsStandardError()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
    }
}
