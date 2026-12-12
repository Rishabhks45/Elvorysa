using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Elvorysa.Mobile.Services;

// Bounded public-only cache; authenticated responses must never enter this service.
// Online requests always read the server. Offline snapshots are advisory.
public sealed class PublicCatalogCache(string root, string origin, Func<bool> online, TimeProvider clock)
{
    private const int MaxEntryBytes = 1024 * 1024;
    private const long MaxTotalBytes = 16L * 1024 * 1024;
    private const int MaxEntries = 80;
    private static readonly TimeSpan MaxAge = TimeSpan.FromDays(7);
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly Dictionary<string, PendingWrites> pendingWrites = new();
    private long requestSequence;
    private int offlineRead;

    private sealed class PendingWrites
    {
        public int Count;
        public long LatestCompleted;
    }
    public bool UsedOfflineData => Volatile.Read(ref offlineRead) != 0;

    private static bool Allowed(string route)
    {
        var path = route.Split('?', 2)[0];
        return route.Length <= 4096 && (path is "api/v1/cms/homepage" or "api/v1/products" or "api/v1/categories"
            or "api/v1/brands" or "api/v1/catalog-filters" or "api/v1/cms/collections" or "api/v1/offers"
            || path.StartsWith("api/v1/products/", StringComparison.Ordinal) && path["api/v1/products/".Length..].Length > 0 && !path["api/v1/products/".Length..].Contains('/')
            || path.StartsWith("api/v1/cms/collections/", StringComparison.Ordinal) && path["api/v1/cms/collections/".Length..].Length > 0 && !path["api/v1/cms/collections/".Length..].Contains('/'));
    }

    public async Task<T> ReadAsync<T>(string route, Func<CancellationToken, Task<T>> load, CancellationToken ct = default) where T : class
    {
        if (!Allowed(route)) throw new ArgumentException("Route is not a cacheable public catalog endpoint.", nameof(route));
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(origin + "\n" + typeof(T).FullName + "\n" + route)));
        var path = Path.Combine(root, key + ".json");
        ct.ThrowIfCancellationRequested();
        if (online())
        {
            // Do not hide authentication, validation, missing-product or server failures.
            long sequence;
            PendingWrites pending;
            await gate.WaitAsync(ct);
            try
            {
                sequence = ++requestSequence;
                if (!pendingWrites.TryGetValue(key, out pending!))
                    pendingWrites.Add(key, pending = new PendingWrites());
                pending.Count++;
            }
            finally { gate.Release(); }

            try
            {
                var fresh = await load(ct);
                await gate.WaitAsync(ct);
                try
                {
                    if (sequence < pending.LatestCompleted) return fresh;
                    pending.LatestCompleted = sequence;
                    Directory.CreateDirectory(root);
                    var bytes = JsonSerializer.SerializeToUtf8Bytes(fresh);
                    if (bytes.Length <= MaxEntryBytes)
                    {
                        var temp = path + ".tmp";
                        try
                        {
                            await File.WriteAllBytesAsync(temp, bytes, ct);
                            File.Move(temp, path, true);
                            File.SetLastWriteTimeUtc(path, clock.GetUtcNow().UtcDateTime);
                        }
                        finally { if (File.Exists(temp)) File.Delete(temp); }
                        Prune();
                    }
                    else if (File.Exists(path)) File.Delete(path);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException) { }
                finally { gate.Release(); }
                return fresh;
            }
            finally
            {
                await gate.WaitAsync();
                try
                {
                    if (--pending.Count == 0) pendingWrites.Remove(key);
                }
                finally { gate.Release(); }
            }
        }

        await gate.WaitAsync(ct);
        try
        {
            var info = new FileInfo(path);
            if (info.Exists && info.Length <= MaxEntryBytes && clock.GetUtcNow().UtcDateTime - info.LastWriteTimeUtc <= MaxAge)
            {
                var bytes = await File.ReadAllBytesAsync(path, ct);
                if (bytes.Length <= MaxEntryBytes && JsonSerializer.Deserialize<T>(bytes) is { } cached)
                {
                    Interlocked.Exchange(ref offlineRead, 1);
                    return cached;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException) { }
        finally { gate.Release(); }
        throw new HttpRequestException("No recent offline catalog snapshot is available.");
    }

    private void Prune()
    {
        var files = new DirectoryInfo(root).EnumerateFiles("*.json").OrderByDescending(x => x.LastWriteTimeUtc).ToArray();
        long bytes = 0;
        int count = 0;
        foreach (var file in files)
        {
            if (clock.GetUtcNow().UtcDateTime - file.LastWriteTimeUtc > MaxAge || count >= MaxEntries || bytes + file.Length > MaxTotalBytes)
            { file.Delete(); continue; }
            count++;
            bytes += file.Length;
        }
    }
}
