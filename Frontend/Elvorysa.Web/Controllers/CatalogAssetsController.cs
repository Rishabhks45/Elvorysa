using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace Elvorysa.Web.Controllers;

[ApiController]
[Route("uploads/catalog-demo")]
public sealed class CatalogAssetsController(IHttpClientFactory factory, IMemoryCache cache) : ControllerBase
{
    private const int MaxSvgBytes = 65536;
    private static readonly Regex AllowedFilePattern = new(
        @"^(serum|lipstick|cream|oil|perfume|wash|sunscreen|blush|clarify|cleanser|baby|sponge)\.svg$",
        RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50));

    [HttpGet("{file}")]
    public async Task<IActionResult> Get(string file, CancellationToken ct)
    {
        if (!AllowedFilePattern.IsMatch(file))
            return StatusCode(StatusCodes.Status404NotFound);

        var cacheKey = "catalog-asset:" + file;
        if (cache.TryGetValue(cacheKey, out byte[]? cached) && cached is not null)
            return SvgResult(cached);

        using var client = factory.CreateClient("BackendBff");
        using var response = await client.GetAsync("uploads/catalog-demo/" + file, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode ||
            response.Content.Headers.ContentType?.MediaType != "image/svg+xml" ||
            response.Content.Headers.ContentLength is > MaxSvgBytes)
        {
            return StatusCode(StatusCodes.Status404NotFound);
        }

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var buffer = new MemoryStream();
        var chunk = new byte[4096];
        int read;
        while ((read = await stream.ReadAsync(chunk.AsMemory(), ct)) != 0)
        {
            if (buffer.Length + read > MaxSvgBytes)
                return StatusCode(StatusCodes.Status404NotFound);
            await buffer.WriteAsync(chunk.AsMemory(0, read), ct);
        }

        var bytes = buffer.ToArray();
        cache.Set(cacheKey, bytes, TimeSpan.FromHours(1));
        return SvgResult(bytes);
    }

    private FileContentResult SvgResult(byte[] bytes)
    {
        Response.Headers.CacheControl = "public,max-age=3600";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Content-Security-Policy"] = "default-src 'none'; sandbox";
        return File(bytes, "image/svg+xml");
    }
}
