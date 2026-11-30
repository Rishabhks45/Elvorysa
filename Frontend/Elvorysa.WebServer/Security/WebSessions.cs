using System.Security.Cryptography;
using Elvorysa.Contracts;
using Microsoft.Extensions.Caching.Memory;

namespace Elvorysa.WebServer.Security;

// Opaque cookie identifies a server-side session; JWTs never enter browser storage.
public sealed class WebSessions : IDisposable
{
    private readonly MemoryCache cache = new(new MemoryCacheOptions { SizeLimit = 10000 });

    public sealed class Entry(AuthResponse auth)
    {
        public AuthResponse Auth { get; set; } = auth;
        public SemaphoreSlim Gate { get; } = new(1, 1);
        public bool Revoked { get; set; }
    }

    public string Add(AuthResponse auth)
    {
        var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        cache.Set(id, new Entry(auth), new MemoryCacheEntryOptions { Size = 1, AbsoluteExpiration = auth.RefreshTokenExpiresAt });
        return id;
    }

    public Entry? Find(string? id) => id is { Length: 64 } && cache.TryGetValue<Entry>(id, out var entry) ? entry : null;
    public void Remove(string? id) { if (id is not null) cache.Remove(id); }
    public void Dispose() => cache.Dispose();
}
