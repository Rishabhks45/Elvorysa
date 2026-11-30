using System.Text.RegularExpressions;

namespace Elvorysa.Mobile.Configuration;

// Only public catalog routes are accepted from external callers. No authentication,
// checkout, account, callback, or arbitrary URL is ever dispatched from this scheme.
public static class DeepLinks
{
    public static string? Route(string? raw)
    {
        if (raw is null || raw.Length > 260 || !Uri.TryCreate(raw, UriKind.Absolute, out var uri) ||
            !uri.Scheme.Equals("elvorysa", StringComparison.OrdinalIgnoreCase) ||
            !uri.IsDefaultPort || !string.IsNullOrEmpty(uri.UserInfo) ||
            !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment)) return null;
        // Reject paths with extra segments, encoded characters or URI normalization tricks.
        var prefix = "elvorysa://" + uri.Host + "/";
        if (!raw.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return null;
        var slug = raw[prefix.Length..];
        if (!Regex.IsMatch(slug, "^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50))) return null;
        return uri.Host switch
        {
            "product" when slug.Length <= 220 => "/product/" + slug,
            "collections" when slug.Length <= 180 => "/collections/" + slug,
            _ => null
        };
    }
}
