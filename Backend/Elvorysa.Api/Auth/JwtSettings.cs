namespace Elvorysa.Api.Auth;

public sealed class JwtSettings
{
    public string Issuer { get; set; } = "Elvorysa.Api";
    public string Audience { get; set; } = "Elvorysa.Clients";
    public string SigningKey { get; set; } = "";
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
    public static bool HasValidKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return false;
        try { return Convert.FromBase64String(key).Length >= 32; }
        catch (FormatException) { return false; }
    }
}
