using Microsoft.AspNetCore.Mvc;

namespace Elvorysa.WebServer.Controllers;

// Only fixed campaign assets and their bundled fallbacks may be served.
[ApiController]
[Route("images/editorial")]
public sealed class EditorialAssetsController(IWebHostEnvironment environment) : ControllerBase
{
    [HttpGet("{file}")]
    public IActionResult Get(string file)
    {
        var fallback = file switch
        {
            "collection.webp" => "hero-reference.jpg",
            "skincare.webp" => "hero-skin.svg",
            "makeup.webp" => "hero-makeup.svg",
            "body-care.webp" => "hero-reference.jpg",
            _ => null
        };
        if (fallback is null) return NotFound();
        var root = Path.Combine(environment.WebRootPath, "images");
        var photo = Path.Combine(root, "campaigns", file);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Content-Security-Policy"] = "default-src 'none'; sandbox";
        if (System.IO.File.Exists(photo))
        {
            Response.Headers.CacheControl = "public,max-age=3600";
            return PhysicalFile(photo, "image/webp");
        }
        var existing = Path.Combine(root, fallback);
        if (!System.IO.File.Exists(existing)) return NotFound();
        Response.Headers.CacheControl = "no-cache";
        return PhysicalFile(existing, fallback.EndsWith(".svg", StringComparison.Ordinal) ? "image/svg+xml" : "image/jpeg");
    }
}
