using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;

namespace Elvorysa.Web.Controllers;

[ApiController]
[Route("uploads/catalog-demo")]
public sealed class CatalogAssetsController(IHttpClientFactory factory) : ControllerBase
{
    private const int MaxSvgBytes = 65536;
    private const int MaxWebpBytes = 1024 * 1024;
    private static readonly Regex AllowedFilePattern = new(
        @"^(serum|lipstick|cream|oil|perfume|wash|sunscreen|blush|clarify|cleanser|baby|sponge)\.(svg|webp)$",
        RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50));

    [HttpGet("{file}")]
    public async Task<IActionResult> Get(string file, CancellationToken ct)
    {
        if (!AllowedFilePattern.IsMatch(file)) return NotFound();
        var name = Path.GetFileNameWithoutExtension(file);
        using var client = factory.CreateClient("BackendBff");
        // Always explicitly request the WebP from the API before the legacy SVG.
        // Do not cache missing-photo fallbacks: adding a file must take effect immediately.
        foreach (var candidate in new[] { name + ".webp", name + ".svg" })
        {
            using var response = await client.GetAsync("uploads/catalog-demo/" + candidate,
                HttpCompletionOption.ResponseHeadersRead, ct);
            var mediaType = response.Content.Headers.ContentType?.MediaType;
            var limit = mediaType switch
            {
                "image/svg+xml" when candidate.EndsWith(".svg", StringComparison.Ordinal) => MaxSvgBytes,
                "image/webp" => MaxWebpBytes,
                _ => 0
            };
            if (!response.IsSuccessStatusCode || limit == 0 || response.Content.Headers.ContentLength > limit)
                continue;
            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var buffer = new MemoryStream();
            var chunk = new byte[4096];
            int read;
            bool oversized = false;
            while ((read = await stream.ReadAsync(chunk.AsMemory(), ct)) != 0)
            {
                if (buffer.Length + read > limit) { oversized = true; break; }
                await buffer.WriteAsync(chunk.AsMemory(0, read), ct);
            }
            if (oversized) continue;
            var bytes = buffer.ToArray();
            if (mediaType == "image/webp" &&
                (bytes.Length < 12 || !bytes.AsSpan(0,4).SequenceEqual("RIFF"u8) ||
                 !bytes.AsSpan(8,4).SequenceEqual("WEBP"u8))) continue;
            Response.Headers.CacheControl = mediaType == "image/webp" ? "public,max-age=3600" : "no-store";
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            Response.Headers["Content-Security-Policy"] = "default-src 'none'; sandbox";
            return File(bytes, mediaType!);
        }
        Response.Headers.CacheControl = "no-store";
        return NotFound();
    }
}
