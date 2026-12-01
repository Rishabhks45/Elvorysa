using System.Reflection;

namespace Elvorysa.Mobile.Configuration;

public sealed record ApiConfiguration(Uri BaseAddress)
{
    public static ApiConfiguration Load()
    {
        var value = typeof(ApiConfiguration).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(x => x.Key == "ElvorysaApiBaseUrl").Value;
#if DEBUG && ANDROID && !ELVORYSA_NATIVE_RAZORPAY_TEST
        var emulator = Microsoft.Maui.Devices.DeviceInfo.Current.DeviceType == Microsoft.Maui.Devices.DeviceType.Virtual;
        var useDefault = typeof(ApiConfiguration).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .SingleOrDefault(x => x.Key == "ElvorysaUseEmulatorDefault")?.Value;
        if (emulator && string.Equals(useDefault, "true", StringComparison.OrdinalIgnoreCase))
            value = "http://10.0.2.2:5081/";
        return Create(value, allowEmulatorHttp: emulator);
#else
        return Create(value);
#endif
    }

    public static ApiConfiguration Create(string? value, bool allowEmulatorHttp = false)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && !(allowEmulatorHttp && IsEmulatorApi(uri))) ||
            !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) ||
            !string.IsNullOrEmpty(uri.Fragment))
            throw new InvalidOperationException("A valid HTTPS API base address is required. Only Android debug may use the local emulator API.");
        return new(new Uri(uri.AbsoluteUri.TrimEnd('/') + "/"));
    }

    public static bool IsEmulatorApi(Uri uri) =>
        uri.Scheme == Uri.UriSchemeHttp && uri.Host == "10.0.2.2" && uri.Port == 5081;

    public string? ImageUrl(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Uri.TryCreate(BaseAddress, path, out var uri) ||
            !string.IsNullOrEmpty(uri.UserInfo)) return null;
        if (IsEmulatorApi(BaseAddress) && uri.Scheme == Uri.UriSchemeHttp &&
            uri.Port == BaseAddress.Port && (uri.Host == "localhost" || uri.Host == "127.0.0.1"))
            uri = new UriBuilder(uri) { Host = BaseAddress.Host }.Uri;
        if (uri.Scheme != Uri.UriSchemeHttps && !(IsEmulatorApi(BaseAddress) && IsEmulatorApi(uri)))
            return null;
        return uri.AbsoluteUri;
    }
}
