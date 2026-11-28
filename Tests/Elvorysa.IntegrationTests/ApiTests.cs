using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
namespace Elvorysa.IntegrationTests;
public sealed class ApiTests: IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    public ApiTests(WebApplicationFactory<Program> factory)=>_client=factory.CreateClient();
    [Fact] public async Task HealthReturnsOk()=>Assert.Equal(HttpStatusCode.OK,(await _client.GetAsync("/api/v1/health")).StatusCode);
    [Fact] public async Task InvalidPaginationReturnsBadRequest()=>Assert.Equal(HttpStatusCode.BadRequest,(await _client.GetAsync("/api/v1/products?page=0")).StatusCode);
}
