using Elvorysa.Mobile.Services;
using Xunit;

namespace Elvorysa.UnitTests;

public sealed class MobilePublicCatalogCacheTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "elvorysa-test-" + Guid.NewGuid().ToString("N"));
    private readonly TestClock clock = new();
    private bool online = true;
    private PublicCatalogCache Cache(string origin = "https://example.invalid/") => new(root, origin, () => online, clock);

    [Fact]
    public async Task OfflineCatalogUsesPersistedPublicSnapshot()
    {
        var cache = Cache();
        Assert.Equal(new[] { "A" }, await cache.ReadAsync("api/v1/products?page=1", _ => Task.FromResult(new[] { "A" })));
        online = false;
        var restarted = Cache();
        Assert.Equal(new[] { "A" }, await restarted.ReadAsync<string[]>("api/v1/products?page=1", _ => throw new Exception("Must not call network")));
        Assert.True(restarted.UsedOfflineData);
    }

    [Fact]
    public async Task OlderRequestCompletingLastDoesNotOverwriteNewerSnapshot()
    {
        var cache = Cache();
        const string route = "api/v1/categories";
        var older = new TaskCompletionSource<string[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        var pending = cache.ReadAsync(route, _ => older.Task);

        Assert.Equal(new[] { "new" }, await cache.ReadAsync(route, _ => Task.FromResult(new[] { "new" })));
        older.SetResult(new[] { "old" });
        Assert.Equal(new[] { "old" }, await pending);

        online = false;
        Assert.Equal(new[] { "new" }, await Cache().ReadAsync<string[]>(route, _ => throw new Exception("Must not call network")));
    }

    [Fact]
    public async Task OnlineFailureIsNotHiddenByOldSnapshot()
    {
        var cache = Cache();
        await cache.ReadAsync("api/v1/categories", _ => Task.FromResult(new[] { "A" }));
        await Assert.ThrowsAsync<HttpRequestException>(() => cache.ReadAsync<string[]>("api/v1/categories", _ => throw new HttpRequestException("Server failure")));
    }

    [Fact]
    public async Task ExpiredSnapshotAndDifferentOriginAreNotReused()
    {
        var cache = Cache();
        await cache.ReadAsync("api/v1/brands", _ => Task.FromResult(new[] { "A" }));
        online = false;
        await Assert.ThrowsAsync<HttpRequestException>(() => Cache("https://other.invalid/").ReadAsync<string[]>("api/v1/brands", _ => throw new Exception()));
        clock.Now = clock.Now.AddDays(8);
        await Assert.ThrowsAsync<HttpRequestException>(() => cache.ReadAsync<string[]>("api/v1/brands", _ => throw new Exception()));
    }

    [Fact]
    public async Task PrivateRoutesAreRejected()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Cache().ReadAsync("api/v1/customer/account", _ => Task.FromResult(new[] { "private" })));
    }

    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }
    public void Dispose() { if (Directory.Exists(root)) Directory.Delete(root, true); }
}
