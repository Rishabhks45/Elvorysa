using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;

namespace Elvorysa.Web.Controllers;

[ApiController]
[Route("uploads")]
public sealed class CatalogAssetsController(IHttpClientFactory factory) : ControllerBase
{
    private const int MaxWebpBytes = 1024 * 1024;
    private static readonly Regex AllowedProductSlugPattern = new(
        @"^[a-z0-9]+(?:-[a-z0-9]+)*$",
        RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50));
    private static readonly Regex AllowedProductFilePattern = new(
        @"^[1-4]\.webp$",
        RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50));

    [HttpGet("products/{slug}/{file}")]
    public Task<IActionResult> GetProductImage(string slug, string file, CancellationToken ct)
    {
        if (!AllowedProductSlugPattern.IsMatch(slug) || !AllowedProductFilePattern.IsMatch(file))
            return Task.FromResult<IActionResult>(NotFound());
        return ProxyWebpAssetAsync($"uploads/products/{slug}/{file}", "public,max-age=86400", ct);
    }

    private async Task<IActionResult> ProxyWebpAssetAsync(string upstreamPath, string cacheControl, CancellationToken ct)
    {
        using var client = factory.CreateClient("BackendBff");
        using var response = await client.GetAsync(upstreamPath, HttpCompletionOption.ResponseHeadersRead, ct);
        var mediaType = response.Content.Headers.ContentType?.MediaType;
        if (!response.IsSuccessStatusCode || mediaType != "image/webp" || response.Content.Headers.ContentLength > MaxWebpBytes)
        {
            Response.Headers.CacheControl = "no-store";
            return NotFound();
        }

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var buffer = new MemoryStream();
        var chunk = new byte[4096];
        int read;
        while ((read = await stream.ReadAsync(chunk.AsMemory(), ct)) != 0)
        {
            if (buffer.Length + read > MaxWebpBytes)
            {
                Response.Headers.CacheControl = "no-store";
                return NotFound();
            }
            await buffer.WriteAsync(chunk.AsMemory(0, read), ct);
        }

        var bytes = buffer.ToArray();
        if (bytes.Length < 12 || !bytes.AsSpan(0, 4).SequenceEqual("RIFF"u8) || !bytes.AsSpan(8, 4).SequenceEqual("WEBP"u8))
        {
            Response.Headers.CacheControl = "no-store";
            return NotFound();
        }

        Response.Headers.CacheControl = cacheControl;
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Content-Security-Policy"] = "default-src 'none'; sandbox";
        return File(bytes, "image/webp");
    }
}
