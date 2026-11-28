using System.Security.Cryptography;
using System.Text;
using Elvorysa.Application.Payments;
using Microsoft.Extensions.Configuration;

namespace Elvorysa.Infrastructure.Payments;

// AES-256-GCM with a fresh 96-bit nonce for each encryption and a 128-bit tag.
// The encryption key MUST live outside PostgreSQL and outside source control.
public sealed class GatewaySecretProtector(IConfiguration configuration) : IGatewaySecretProtector
{
    private byte[] Key()
    {
        try
        {
            var key = Convert.FromBase64String(configuration["PaymentSecrets:EncryptionKey"] ?? "");
            if (key.Length == 32) return key;
            CryptographicOperations.ZeroMemory(key);
        }
        catch (FormatException) { }
        throw new GatewayConfigurationException("Payment credential encryption is not configured.", 503);
    }
    public string Protect(string plaintext, string context)
    {
        var key = Key();
        var plain = Encoding.UTF8.GetBytes(plaintext);
        try
        {
            using var aes = new AesGcm(key, 16);
            var nonce = RandomNumberGenerator.GetBytes(12);
            var cipher = new byte[plain.Length];
            var tag = new byte[16];
            aes.Encrypt(nonce, plain, cipher, tag, Encoding.UTF8.GetBytes(context));
            return "v1:" + Convert.ToBase64String(nonce.Concat(tag).Concat(cipher).ToArray());
        }
        finally { CryptographicOperations.ZeroMemory(key); CryptographicOperations.ZeroMemory(plain); }
    }
    public string Unprotect(string ciphertext, string context)
    {
        var key = Key();
        byte[]? plain = null;
        try
        {
            if (!ciphertext.StartsWith("v1:", StringComparison.Ordinal)) throw new CryptographicException();
            var bytes = Convert.FromBase64String(ciphertext[3..]);
            if (bytes.Length < 29) throw new CryptographicException();
            plain = new byte[bytes.Length - 28];
            using var aes = new AesGcm(key, 16);
            aes.Decrypt(bytes.AsSpan(0, 12), bytes.AsSpan(28), bytes.AsSpan(12, 16), plain, Encoding.UTF8.GetBytes(context));
            return Encoding.UTF8.GetString(plain);
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        { throw new GatewayConfigurationException("Payment credentials cannot be decrypted.", 503); }
        finally { CryptographicOperations.ZeroMemory(key); if (plain is not null) CryptographicOperations.ZeroMemory(plain); }
    }
}
