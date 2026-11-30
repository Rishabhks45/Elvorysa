using System.Reflection;
using Microsoft.Maui.ApplicationModel;

namespace Elvorysa.Mobile.Configuration;

// A build-time trusted HTTPS storefront. Never pass bearer tokens, gift codes or
// Razorpay credentials in browser URLs. The customer signs in independently.
public static class PaymentHandoff
{
    public static Uri OrderUrl(Guid orderId) => StoreUrl($"checkout?orderId={orderId:D}");
    public static Uri ProductUrl(string slug) => StoreUrl("product/" + Uri.EscapeDataString(slug));
    private static Uri StoreUrl(string path)
    {
        var value = typeof(PaymentHandoff).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(x => x.Key == "ElvorysaStoreBaseUrl").Value;
        if (!Uri.TryCreate(value, UriKind.Absolute, out var origin) || origin.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(origin.UserInfo) || !string.IsNullOrEmpty(origin.Query) || !string.IsNullOrEmpty(origin.Fragment))
            throw new InvalidOperationException("Configure the trusted HTTPS storefront.");
        return new Uri(new Uri(origin.AbsoluteUri.TrimEnd('/') + "/"), path);
    }
    public static Task<bool> OpenAsync(Guid orderId) => Browser.Default.OpenAsync(OrderUrl(orderId), BrowserLaunchMode.External);
}
