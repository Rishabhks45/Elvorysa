using System.Security.Cryptography;
using System.Text;

namespace Elvorysa.Api.Auth;

/// <summary>
/// Validates requests forwarded over private/HTTP transport from the trusted TLS-terminating BFF host.
/// </summary>
internal static class TrustedBffProxy
{
    public static bool IsAuthorized(HttpRequest request, IConfiguration config)
    {
        if (!string.Equals(config["TrustedBff:AllowHttp"], "true", StringComparison.OrdinalIgnoreCase))
            return false;

        var secret = config["TrustedBff:Secret"];
        if (string.IsNullOrWhiteSpace(secret) || secret.Length < 32)
            return false;

        if (!string.Equals(request.Headers["X-Elvorysa-Forwarded-Proto"].ToString(), "https", StringComparison.OrdinalIgnoreCase))
            return false;

        var supplied = request.Headers["X-Elvorysa-Bff-Secret"].ToString();
        var expectedBytes = Encoding.UTF8.GetBytes(secret);
        var suppliedBytes = Encoding.UTF8.GetBytes(supplied);
        return expectedBytes.Length == suppliedBytes.Length &&
            CryptographicOperations.FixedTimeEquals(expectedBytes, suppliedBytes);
    }
}
