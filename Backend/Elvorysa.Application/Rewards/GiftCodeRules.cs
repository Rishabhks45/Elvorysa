using System.Security.Cryptography;
using System.Text;

namespace Elvorysa.Application.Rewards;
public static class GiftCodeRules
{
    // 256 bits of entropy; store only the SHA-256 digest. No reversible secret.
    public static string Generate()=>Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    public static string Hash(string code)
    {
        if(code is null||code.Length!=64||!code.All(char.IsAsciiHexDigit))
            throw new ArgumentException("Invalid gift card code.");
        return Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(code.ToUpperInvariant())));
    }
}
