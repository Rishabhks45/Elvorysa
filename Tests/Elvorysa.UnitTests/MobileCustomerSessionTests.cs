using System.Net;
using System.Net.Http.Json;
using Elvorysa.ApiClient;
using Elvorysa.Contracts;
using Elvorysa.Mobile.Authentication;
using Xunit;

namespace Elvorysa.UnitTests;

public sealed class MobileCustomerSessionTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static AuthResponse Response(Guid user, string token = "first", int seconds = 300, UserRole role = UserRole.Customer) =>
        new(token, Now.AddSeconds(seconds), "refresh-" + token, Now.AddDays(2),
            new(user, "A", "Customer", "customer@example.invalid", null, role, true, false));

    [Fact]
    public async Task RestartRestoresCustomerAndLogoutPreventsAnotherRestore()
    {
        var user = Guid.NewGuid();
        var store = new MemoryStore();
        var handler = new FakeHandler((path, _) => path.EndsWith("/logout")
            ? new(HttpStatusCode.OK)
            : Ok(path.EndsWith("/login") ? Response(user) : Response(user, "rotated")));
        await Create(handler, store).LoginAsync(new("customer@example.invalid", "test-password"));

        var restarted = Create(handler, store);
        await restarted.RestoreAsync();
        Assert.Equal(user, restarted.User?.Id);
        Assert.Equal("refresh-rotated", store.Token);
        await restarted.LogoutAsync();
        Assert.Null(restarted.User);
        Assert.Null(store.Token);

        var afterLogout = Create(handler, store);
        await afterLogout.RestoreAsync();
        Assert.Null(afterLogout.User);
        Assert.Equal(1, handler.RefreshCount);
    }

    [Fact]
    public async Task ConcurrentExpiryChecksRotateOnlyOnceAndPersistNewCredential()
    {
        var user = Guid.NewGuid();
        var store = new MemoryStore();
        var handler = new FakeHandler((path, _) => path.EndsWith("/login") ? Ok(Response(user, seconds: 10)) : Ok(Response(user, "rotated")));
        var session = Create(handler, store);
        await session.LoginAsync(new("customer@example.invalid", "test-password"));
        var owner = session.Identity!;
        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => session.GetAccessTokenAsync(expected: owner)));
        Assert.All(results, x => Assert.Equal("rotated", x));
        Assert.Equal(1, handler.RefreshCount);
        Assert.Equal("refresh-rotated", store.Token);
        Assert.Same(owner, session.Identity);
    }

    [Fact]
    public async Task RejectedRefreshClearsPersistedSession()
    {
        var store = new MemoryStore { Token = "revoked" };
        var session = Create(new FakeHandler((_, _) => new(HttpStatusCode.Unauthorized)), store);
        await session.RestoreAsync();
        Assert.Null(session.Identity);
        Assert.Null(store.Token);
    }

    [Fact]
    public async Task LateUnauthorizedDoesNotInvalidateRotatedToken()
    {
        var user = Guid.NewGuid();
        var store = new MemoryStore();
        var handler = new FakeHandler((path, _) => path.EndsWith("/login") ? Ok(Response(user, seconds: 10)) : Ok(Response(user, "rotated")));
        var session = Create(handler, store);
        await session.LoginAsync(new("customer@example.invalid", "test-password"));
        var owner = session.Identity!;
        await session.GetAccessTokenAsync(expected: owner);
        await session.RejectAccessTokenAsync(owner, "first");
        Assert.Same(owner, session.Identity);
        await session.RejectAccessTokenAsync(owner, "rotated");
        Assert.Null(session.Identity);
        Assert.Null(store.Token);
    }

    [Fact]
    public async Task StaffLoginDoesNotPersistCredentials()
    {
        var store = new MemoryStore();
        var session = Create(new FakeHandler((path, _) => path.EndsWith("/logout") ? new(HttpStatusCode.OK) : Ok(Response(Guid.NewGuid(), role: UserRole.Admin))), store);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => session.LoginAsync(new("staff@example.invalid", "test-password")));
        Assert.Null(session.User);
        Assert.Null(store.Token);
    }

    [Fact]
    public async Task RefreshCannotSwitchAccount()
    {
        var user = Guid.NewGuid();
        var store = new MemoryStore();
        var session = Create(new FakeHandler((path, _) => path.EndsWith("/login") ? Ok(Response(user, seconds: 10)) : Ok(Response(Guid.NewGuid(), "unexpected"))), store);
        await session.LoginAsync(new("customer@example.invalid", "test-password"));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => session.GetAccessTokenAsync());
        Assert.Null(session.Identity);
        Assert.Null(store.Token);
    }

    [Fact]
    public async Task TemporaryRefreshFailureRetainsCredentialForRetry()
    {
        var store = new MemoryStore { Token = "saved" };
        var session = Create(new FakeHandler((_, _) => new(HttpStatusCode.ServiceUnavailable)), store);
        await Assert.ThrowsAsync<HttpRequestException>(() => session.RestoreAsync());
        Assert.Equal("saved", store.Token);
        Assert.Null(session.Identity);
    }

    private static CustomerSession Create(FakeHandler handler, MemoryStore store) =>
        new(new AuthApiClient(new HttpClient(handler) { BaseAddress = new Uri("https://example.invalid/") }), store, new FixedClock());
    private static HttpResponseMessage Ok(AuthResponse value) => new(HttpStatusCode.OK) { Content = JsonContent.Create(ApiResponse<AuthResponse>.Ok(value)) };
    private sealed class FixedClock : TimeProvider { public override DateTimeOffset GetUtcNow() => Now; }
    private sealed class MemoryStore : IRefreshCredentialStore
    {
        public string? Token;
        public Task<string?> ReadAsync() => Task.FromResult(Token);
        public Task WriteAsync(string credential) { Token = credential; return Task.CompletedTask; }
        public void Remove() => Token = null;
    }
    private sealed class FakeHandler(Func<string, HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public int RefreshCount;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path.EndsWith("/refresh-token")) Interlocked.Increment(ref RefreshCount);
            return Task.FromResult(respond(path, request));
        }
    }
}
