using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;

namespace Elvorysa.WebServer.Controllers;

[ApiController]
[Route("uploads")]
public sealed class CatalogAssetsController(IHttpClientFactory factory) : ControllerBase
{
    private const int MaxProductWebpBytes = 1024 * 1024;
    private const int MaxCmsImageBytes = 2 * 1024 * 1024;
    private static readonly byte[] PngSignature = [137, 80, 78, 71, 13, 10, 26, 10];
    private static readonly Regex AllowedProductSlugPattern = new(
        @"^[a-z0-9]+(?:-[a-z0-9]+)*$",
        RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50));
    private static readonly Regex AllowedProductFilePattern = new(
        @"^[1-4]\.webp$",
        RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50));

    [HttpGet("products/{slug}/{file}")]
    public async Task<IActionResult> GetProductImage(string slug, string file, CancellationToken ct)
    {
        if (!AllowedProductSlugPattern.IsMatch(slug) || !AllowedProductFilePattern.IsMatch(file))
            return NotFound();

        var bytes = await ReadBoundedAssetAsync($"uploads/products/{slug}/{file}", "image/webp", MaxProductWebpBytes, ct);
        if (bytes is null || !HasWebpSignature(bytes))
            return RejectAsset();

        return ServeImage(bytes, "image/webp", "public,max-age=86400");
    }

    [HttpGet("cms/{file}")]
    public async Task<IActionResult> GetCmsImage(string file, CancellationToken ct)
    {
        var ext = Path.GetExtension(file);
        var expectedMediaType = ext switch
        {
            ".png" => "image/png",
            ".jpg" => "image/jpeg",
            ".webp" => "image/webp",
            _ => null
        };
        if (expectedMediaType is null)
            return NotFound();

        var stem = file[..^ext.Length];
        if (stem.Length != 32 || !Guid.TryParseExact(stem, "N", out var id))
            return NotFound();

        var bytes = await ReadBoundedAssetAsync($"uploads/cms/{id:N}{ext}", expectedMediaType, MaxCmsImageBytes, ct);
        if (bytes is null || !HasExpectedSignature(ext, bytes))
            return RejectAsset();

        return ServeImage(bytes, expectedMediaType, "public,max-age=3600");
    }

    private async Task<byte[]?> ReadBoundedAssetAsync(string upstreamPath, string expectedMediaType, int maxBytes, CancellationToken ct)
    {
        using var client = factory.CreateClient("BackendBff");
        using var response = await client.GetAsync(upstreamPath, HttpCompletionOption.ResponseHeadersRead, ct);
        var mediaType = response.Content.Headers.ContentType?.MediaType;
        if (!response.IsSuccessStatusCode || mediaType != expectedMediaType || response.Content.Headers.ContentLength > maxBytes)
            return null;

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];
        int read;
        while ((read = await stream.ReadAsync(chunk.AsMemory(), ct)) != 0)
        {
            if (buffer.Length + read > maxBytes)
                return null;
            await buffer.WriteAsync(chunk.AsMemory(0, read), ct);
        }

        return buffer.ToArray();
    }

    private IActionResult RejectAsset()
    {
        Response.Headers.CacheControl = "no-store";
        return NotFound();
    }

    private FileContentResult ServeImage(byte[] bytes, string mediaType, string cacheControl)
    {
        Response.Headers.CacheControl = cacheControl;
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Content-Security-Policy"] = "default-src 'none'; sandbox";
        return File(bytes, mediaType);
    }

    private static bool HasExpectedSignature(string ext, byte[] bytes) => ext switch
    {
        ".png" => bytes.Length >= 45 && bytes.AsSpan(0, 8).SequenceEqual(PngSignature),
        ".jpg" => bytes.Length >= 16 && bytes[0] == 0xFF && bytes[1] == 0xD8,
        ".webp" => HasWebpSignature(bytes),
        _ => false
    };

    private static bool HasWebpSignature(byte[] bytes) =>
        bytes.Length >= 12 && bytes.AsSpan(0, 4).SequenceEqual("RIFF"u8) && bytes.AsSpan(8, 4).SequenceEqual("WEBP"u8);
}
