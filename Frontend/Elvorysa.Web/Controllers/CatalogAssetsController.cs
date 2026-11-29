using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace Elvorysa.Web.Controllers;

[ApiController]
[Route("uploads/catalog-demo")]
public sealed class CatalogAssetsController(IHttpClientFactory factory, IMemoryCache cache) : ControllerBase
{
    private const int MaxSvgBytes = 65536;
    private const int MaxWebpBytes = 1024 * 1024;
    private sealed record CachedAsset(byte[] Bytes, string ContentType);
    private static readonly Regex AllowedFilePattern = new(
        @"^(serum|lipstick|cream|oil|perfume|wash|sunscreen|blush|clarify|cleanser|baby|sponge)\.svg$",
        RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50));

    [HttpGet("{file}")]
    public async Task<IActionResult> Get(string file, CancellationToken ct)
    {
        if (!AllowedFilePattern.IsMatch(file))
            return StatusCode(StatusCodes.Status404NotFound);

        var cacheKey = "catalog-asset:" + file;
        if (cache.TryGetValue(cacheKey, out CachedAsset? cached) && cached is not null)
            return AssetResult(cached.Bytes, cached.ContentType);

        using var client = factory.CreateClient("BackendBff");
        using var response = await client.GetAsync("uploads/catalog-demo/" + file, HttpCompletionOption.ResponseHeadersRead, ct);
        var mediaType = response.Content.Headers.ContentType?.MediaType;
        var limit = mediaType switch
        {
            "image/svg+xml" => MaxSvgBytes,
            "image/webp" => MaxWebpBytes,
            _ => 0
        };
        if (!response.IsSuccessStatusCode || limit == 0 || response.Content.Headers.ContentLength > limit)
            return StatusCode(StatusCodes.Status404NotFound);

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var buffer = new MemoryStream();
        var chunk = new byte[4096];
        int read;
        while ((read = await stream.ReadAsync(chunk.AsMemory(), ct)) != 0)
        {
            if (buffer.Length + read > limit)
                return StatusCode(StatusCodes.Status404NotFound);
            await buffer.WriteAsync(chunk.AsMemory(0, read), ct);
        }

        var bytes = buffer.ToArray();
        if (mediaType == "image/webp" &&
            (bytes.Length < 12 || !bytes.AsSpan(0,4).SequenceEqual("RIFF"u8) ||
             !bytes.AsSpan(8,4).SequenceEqual("WEBP"u8)))
            return StatusCode(StatusCodes.Status404NotFound);
        cache.Set(cacheKey, new CachedAsset(bytes, mediaType!), TimeSpan.FromHours(1));
        return AssetResult(bytes, mediaType!);
    }

    private FileContentResult AssetResult(byte[] bytes, string contentType)
    {
        Response.Headers.CacheControl = "public,max-age=3600";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Content-Security-Policy"] = "default-src 'none'; sandbox";
        return File(bytes, contentType);
    }
}
