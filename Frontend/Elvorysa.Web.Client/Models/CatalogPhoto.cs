namespace GlowBeauty.Models;

// Normalize only the known, bundled demo asset URLs. Merchant URLs remain untouched.
public static class CatalogPhoto
{
    private static readonly HashSet<string> Names = new(StringComparer.Ordinal)
    {
        "serum", "lipstick", "cream", "oil", "perfume", "wash", "sunscreen",
        "blush", "clarify", "cleanser", "baby", "sponge"
    };
    public static string? Url(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return value;
        var path = value.Trim();
        var prefixes = new[] { "/uploads/catalog-demo/", "uploads/catalog-demo/", "/images/", "images/" };
        foreach (var prefix in prefixes)
        {
            if (!path.StartsWith(prefix, StringComparison.Ordinal)) continue;
            var file = path[prefix.Length..];
            if (!file.EndsWith(".svg", StringComparison.Ordinal) && !file.EndsWith(".webp", StringComparison.Ordinal))
                return value;
            var name = file[..file.LastIndexOf('.')];
            if (Names.Contains(name)) return "/uploads/catalog-demo/" + name + ".webp?v=2";
        }
        return value;
    }
}
