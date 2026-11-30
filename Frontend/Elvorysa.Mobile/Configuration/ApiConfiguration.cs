using System.Reflection;

namespace Elvorysa.Mobile.Configuration;

public sealed record ApiConfiguration(Uri BaseAddress)
{
    public static ApiConfiguration Load()
    {
        var value = typeof(ApiConfiguration).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(x => x.Key == "ElvorysaApiBaseUrl").Value;
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo) ||
            !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            throw new InvalidOperationException("A valid HTTPS API base address is required.");
        return new(new Uri(uri.AbsoluteUri.TrimEnd('/') + "/"));
    }

    public string? ImageUrl(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Uri.TryCreate(BaseAddress, path, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo))
            return null;
        return uri.AbsoluteUri;
    }
}
