namespace Elvorysa.Contracts;

public sealed record RegisterRequest(string FirstName, string LastName, string Email, string Password, string? Mobile = null);
public sealed record LoginRequest(string Email, string Password);
public sealed record RefreshTokenRequest(string RefreshToken);
public sealed record ForgotPasswordRequest(string Email);
public sealed record ResetPasswordRequest(string Token, string NewPassword);
public sealed record UserProfileDto(Guid Id, string FirstName, string LastName, string Email, string? Mobile, UserRole Role, bool EmailVerified, bool MobileVerified);
public sealed record AuthResponse(string AccessToken, DateTimeOffset AccessTokenExpiresAt, string RefreshToken, DateTimeOffset RefreshTokenExpiresAt, UserProfileDto User);
public sealed record MessageResponse(string Message);

public static class AuthPolicies
{
    public const string AdminOnly = "AdminOnly";
    public const string StaffOnly = "StaffOnly";
    public const string CustomerOnly = "CustomerOnly";
    public const string VerifiedCustomer = "VerifiedCustomer";
}
