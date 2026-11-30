using Elvorysa.Contracts;
using Elvorysa.Domain.Identity;

namespace Elvorysa.Application.Auth;

public enum AuthStatus { Success, InvalidCredentials, Conflict, InvalidToken, Unavailable }
public sealed record AuthResult(AuthStatus Status, AuthResponse? Session = null);
public sealed record IssuedAccessToken(string Token, DateTimeOffset ExpiresAt);

public interface IPasswordService
{
    string Hash(User user, string password);
    bool Verify(User user, string password, out bool rehashNeeded);
    void VerifyDummy(string password);
}

public interface IAuthTokenIssuer
{
    int RefreshTokenDays { get; }
    IssuedAccessToken Issue(User user, Guid sessionId, DateTimeOffset now, DateTimeOffset sessionExpiresAt);
}

public interface IPasswordResetSender
{
    bool IsConfigured { get; }
    Task SendAsync(string email, string token, CancellationToken ct);
}

public interface IAuthService
{
    Task<AuthResult> RegisterAsync(RegisterRequest request, string? ip, CancellationToken ct);
    Task<AuthResult> LoginAsync(LoginRequest request, string? ip, CancellationToken ct);
    Task<AuthResult> RefreshAsync(RefreshTokenRequest request, string? ip, CancellationToken ct);
    Task<AuthResult> ForgotAsync(ForgotPasswordRequest request, CancellationToken ct);
    Task<AuthResult> ResetAsync(ResetPasswordRequest request, CancellationToken ct);
    Task LogoutAsync(Guid userId, Guid sessionId, string? ip, CancellationToken ct);
    Task LogoutAllAsync(Guid userId, string? ip, CancellationToken ct);
    Task RevokeUserSessionsAsync(Guid actorId, Guid targetUserId, string? ip, CancellationToken ct);
    Task<UserProfileDto?> GetProfileAsync(Guid userId, CancellationToken ct);
    Task<UserProfileDto?> UpdateStaffProfileAsync(Guid userId, UpdateProfileRequest input, CancellationToken ct);
    Task<bool> ValidateSessionAsync(Guid userId, Guid sessionId, string role, bool emailVerified, CancellationToken ct);
}
