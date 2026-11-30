using System.Security.Cryptography;
using System.Text;
using Elvorysa.Application.Auth;
using Elvorysa.Contracts;
using Elvorysa.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using Role = Elvorysa.Domain.Identity.UserRole;

namespace Elvorysa.Persistence.Auth;

public sealed class AuthService(ElvorysaDbContext db, IPasswordService passwords, IAuthTokenIssuer issuer,
    IPasswordResetSender resetSender, TimeProvider clock, ILogger<AuthService> logger) : IAuthService
{
    private static AuthResult Success(AuthResponse? session = null) => new(AuthStatus.Success, session);
    private static AuthResult InvalidLogin() => new(AuthStatus.InvalidCredentials);
    private static AuthResult InvalidToken() => new(AuthStatus.InvalidToken);
    private DateTimeOffset Now => clock.GetUtcNow();
    private static bool Enabled(User? user) => user is { IsActive: true, IsDeleted: false, TwoFactorEnabled: false };
    private static bool Locked(User user, DateTimeOffset now) => user.LockoutEnd is { } until && until > now;

    internal static string NewToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+','-').Replace('/','_');
    internal static string HashToken(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    private static UserProfileDto Profile(User user) => new(user.Id, user.FirstName, user.LastName, user.Email,
        user.Mobile, (Elvorysa.Contracts.UserRole)(int)user.Role, user.EmailVerified, user.MobileVerified);

    // Lock the user row before mutating any credentials or sessions. All auth
    // operations use the same lock ordering, including refresh and password reset.
    private Task<User?> LockUserAsync(Guid id, CancellationToken ct) =>
        db.Users.FromSqlInterpolated($"SELECT * FROM users WHERE id = {id} FOR UPDATE").IgnoreQueryFilters().SingleOrDefaultAsync(ct);
    private Task<User?> LockEmailAsync(string email, CancellationToken ct) =>
        db.Users.FromSqlInterpolated($"SELECT * FROM users WHERE normalized_email = {email} FOR UPDATE").IgnoreQueryFilters().SingleOrDefaultAsync(ct);

    private void Audit(User user, string action, string? ip = null) => db.UserActivityLogs.Add(new UserActivityLog
    {
        UserId = user.Id, EntityId = user.Id, EntityName = "User", Action = action, IpAddress = ip, CreatedAt = Now
    });

    private (RefreshToken Row, AuthResponse Response) NewSession(User user, string? ip, DateTimeOffset now, DateTimeOffset? absoluteExpiry = null)
    {
        var secret = NewToken();
        var row = new RefreshToken
        {
            UserId = user.Id, TokenHash = HashToken(secret), CreatedAt = now,
            ExpiresAt = absoluteExpiry ?? now.AddDays(issuer.RefreshTokenDays), CreatedIp = ip
        };
        db.RefreshTokens.Add(row);
        var access = issuer.Issue(user, row.Id, now, row.ExpiresAt);
        return (row, new AuthResponse(access.Token, access.ExpiresAt, secret, row.ExpiresAt, Profile(user)));
    }

    private static void Revoke(RefreshToken row, DateTimeOffset now, string? ip)
    {
        row.RevokedAt = now;
        row.RevokedIp = ip;
        row.UpdatedAt = now;
    }

    private Task<int> RevokeAllAsync(Guid id, DateTimeOffset now, string? ip, CancellationToken ct) =>
        db.RefreshTokens.Where(x => x.UserId == id && x.RevokedAt == null)
          .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, (DateTimeOffset?)now)
              .SetProperty(x => x.UpdatedAt, (DateTimeOffset?)now).SetProperty(x => x.RevokedIp, ip), ct);

    public async Task<AuthResult> RegisterAsync(RegisterRequest request, string? ip, CancellationToken ct)
    {
        var normalized = AuthInput.NormalizeEmail(request.Email);
        if (await db.Users.IgnoreQueryFilters().AnyAsync(x => x.NormalizedEmail == normalized, ct)) return new(AuthStatus.Conflict);
        var now = Now;
        var user = new User
        {
            FirstName = request.FirstName.Trim(), LastName = request.LastName.Trim(), Email = request.Email.Trim(),
            NormalizedEmail = normalized, Mobile = string.IsNullOrWhiteSpace(request.Mobile) ? null : request.Mobile.Trim(),
            Role = Role.Customer, IsActive = true, EmailVerified = false, MobileVerified = false,
            CreatedAt = now, LastLoginAt = now
        };
        user.PasswordHash = passwords.Hash(user, request.Password);
        db.Users.Add(user);
        var session = NewSession(user, ip, now);
        Audit(user, "CustomerRegistered", ip);
        Elvorysa.Persistence.Settings.EmailOutboxWriter.Add(db,"WELCOME",user.Id.ToString("N"),user.Id,now);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ux_users_normalized_email" })
        { return new(AuthStatus.Conflict); }
        return Success(session.Response);
    }

    public async Task<AuthResult> LoginAsync(LoginRequest request, string? ip, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var user = await LockEmailAsync(AuthInput.NormalizeEmail(request.Email), ct);
        var now = Now;
        if (!Enabled(user) || user is null || Locked(user, now))
        {
            passwords.VerifyDummy(request.Password);
            return InvalidLogin();
        }
        if (user.LockoutEnd is not null) { user.LockoutEnd = null; user.AccessFailedCount = 0; }
        if (!passwords.Verify(user, request.Password, out var rehash))
        {
            user.AccessFailedCount++;
            if (user.AccessFailedCount >= 5)
            {
                user.LockoutEnd = now.AddMinutes(15);
                // Prevent active sessions from bypassing a newly locked account.
                await RevokeAllAsync(user.Id, now, ip, ct);
                Audit(user, "AccountLocked", ip);
            }
            user.UpdatedAt = now;
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return InvalidLogin();
        }
        if (rehash) user.PasswordHash = passwords.Hash(user, request.Password);
        user.AccessFailedCount = 0; user.LockoutEnd = null; user.LastLoginAt = now; user.UpdatedAt = now;
        var session = NewSession(user, ip, now);
        Audit(user, "LoginSucceeded", ip);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Success(session.Response);
    }

    public async Task<AuthResult> RefreshAsync(RefreshTokenRequest request, string? ip, CancellationToken ct)
    {
        var hash = HashToken(request.RefreshToken);
        var userId = await db.RefreshTokens.AsNoTracking().Where(x => x.TokenHash == hash).Select(x => (Guid?)x.UserId).SingleOrDefaultAsync(ct);
        if (userId is null) return InvalidToken();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var user = await LockUserAsync(userId.Value, ct);
        var now = Now;
        if (!Enabled(user) || user is null || Locked(user, now)) return InvalidToken();
        var old = await db.RefreshTokens.SingleOrDefaultAsync(x => x.UserId == user.Id && x.TokenHash == hash, ct);
        if (old is null || old.ExpiresAt <= now) return InvalidToken();
        if (old.RevokedAt is not null)
        {
            // A previously rotated secret presented again is a replay. Revoke all
            // sessions, including the replacement. Clients must single-flight refresh.
            if (old.ReplacedByTokenId is not null)
            {
                await RevokeAllAsync(user.Id, now, ip, ct);
                Audit(user, "RefreshTokenReplay", ip);
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
            }
            return InvalidToken();
        }
        var next = NewSession(user, ip, now, old.ExpiresAt);
        Revoke(old, now, ip);
        old.ReplacedByTokenId = next.Row.Id;
        await db.PushDevices.Where(x=>x.UserId==user.Id&&x.SessionId==old.Id)
            .ExecuteUpdateAsync(s=>s.SetProperty(x=>x.SessionId,next.Row.Id),ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Success(next.Response);
    }

    public async Task<AuthResult> ForgotAsync(ForgotPasswordRequest request, CancellationToken ct)
    {
        if (!resetSender.IsConfigured) return new(AuthStatus.Unavailable);
        string? email = null, secret = null;
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            var user = await LockEmailAsync(AuthInput.NormalizeEmail(request.Email), ct);
            if (user is { IsActive: true, IsDeleted: false })
            {
                var now = Now;
                // Per-account cooldown also limits repeated mail across multiple IPs.
                if (!await db.PasswordResetTokens.AnyAsync(x => x.UserId == user.Id && x.CreatedAt > now.AddMinutes(-1), ct))
                {
                    await db.PasswordResetTokens.Where(x => x.UserId == user.Id && x.UsedAt == null)
                        .ExecuteUpdateAsync(s => s.SetProperty(x => x.UsedAt, (DateTimeOffset?)now).SetProperty(x => x.UpdatedAt, (DateTimeOffset?)now), ct);
                    secret = NewToken(); email = user.Email;
                    db.PasswordResetTokens.Add(new PasswordResetToken { UserId = user.Id, TokenHash = HashToken(secret), CreatedAt = now, ExpiresAt = now.AddMinutes(30) });
                    Audit(user, "PasswordResetRequested");
                    await db.SaveChangesAsync(ct);
                }
            }
            await tx.CommitAsync(ct);
        }
        if (email is not null && secret is not null)
        {
            // Mail is sent after commit; do not log the exception, address or secret.
            try { await resetSender.SendAsync(email, secret, ct); }
            catch (Exception) when (!ct.IsCancellationRequested) { logger.LogWarning("Password reset mail delivery failed."); }
        }
        return Success();
    }

    public async Task<AuthResult> ResetAsync(ResetPasswordRequest request, CancellationToken ct)
    {
        var hash = HashToken(request.Token);
        var userId = await db.PasswordResetTokens.AsNoTracking().Where(x => x.TokenHash == hash).Select(x => (Guid?)x.UserId).SingleOrDefaultAsync(ct);
        if (userId is null) return InvalidToken();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var user = await LockUserAsync(userId.Value, ct);
        if (user is not { IsActive: true, IsDeleted: false }) return InvalidToken();
        var now = Now;
        var token = await db.PasswordResetTokens.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == user.Id && x.TokenHash == hash, ct);
        if (token is null || token.UsedAt is not null || token.ExpiresAt <= now) return InvalidToken();
        user.PasswordHash = passwords.Hash(user, request.NewPassword);
        // The reset link was delivered to the account email. Email verification
        // is otherwise a separate flow; a reset proves control of this mailbox.
        user.EmailVerified = true;
        user.AccessFailedCount = 0; user.LockoutEnd = null; user.UpdatedAt = now;
        await db.PasswordResetTokens.Where(x => x.UserId == user.Id && x.UsedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.UsedAt, (DateTimeOffset?)now).SetProperty(x => x.UpdatedAt, (DateTimeOffset?)now), ct);
        await RevokeAllAsync(user.Id, now, null, ct);
        Audit(user, "PasswordResetCompleted");
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Success();
    }

    public async Task LogoutAsync(Guid userId, Guid sessionId, string? ip, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var user = await LockUserAsync(userId, ct);
        if (user is null) return;
        var token = await db.RefreshTokens.SingleOrDefaultAsync(x => x.Id == sessionId && x.UserId == userId, ct);
        if (token is { RevokedAt: null })
        {
            Revoke(token, Now, ip);
            Audit(user, "Logout", ip);
            await db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);
    }

    public async Task LogoutAllAsync(Guid userId, string? ip, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var user = await LockUserAsync(userId, ct);
        if (user is null) return;
        await RevokeAllAsync(userId, Now, ip, ct);
        Audit(user, "LogoutAll", ip);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task RevokeUserSessionsAsync(Guid actorId, Guid targetUserId, string? ip, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var target = await LockUserAsync(targetUserId, ct);
        if (target is null) return;
        var now = Now;
        await RevokeAllAsync(targetUserId, now, ip, ct);
        db.UserActivityLogs.Add(new UserActivityLog
        {
            UserId = actorId, EntityId = targetUserId, EntityName = "User",
            Action = "AdminRevokedUserSessions", IpAddress = ip, CreatedAt = now
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<UserProfileDto?> GetProfileAsync(Guid userId, CancellationToken ct)
    {
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == userId, ct);
        return Enabled(user) && user is not null ? Profile(user) : null;
    }

    public async Task<UserProfileDto?> UpdateStaffProfileAsync(Guid userId,UpdateProfileRequest input,CancellationToken ct)
    {
        var first=input.FirstName?.Trim();var last=input.LastName?.Trim();var mobile=input.Mobile?.Trim();
        if(string.IsNullOrWhiteSpace(first)||first.Length>100||first.Any(char.IsControl)||string.IsNullOrWhiteSpace(last)||last.Length>100||last.Any(char.IsControl)||
            (!string.IsNullOrEmpty(mobile)&&!System.Text.RegularExpressions.Regex.IsMatch(mobile,@"^\+?[0-9]{7,15}$")))
            throw new Elvorysa.Application.Catalog.CatalogException("Enter valid names and mobile number.");
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        var user=await LockUserAsync(userId,ct);
        if(!Enabled(user)||user is null||Locked(user,Now)||user.Role is not (Role.Admin or Role.BackofficeUser))return null;
        user.FirstName=first;user.LastName=last;
        mobile=string.IsNullOrEmpty(mobile)?null:mobile;
        if(user.Mobile!=mobile){user.Mobile=mobile;user.MobileVerified=false;}
        user.UpdatedAt=Now;Audit(user,"StaffProfileUpdated");
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return Profile(user);
    }

    public async Task<bool> ValidateSessionAsync(Guid userId, Guid sessionId, string role, bool emailVerified, CancellationToken ct)
    {
        if (!Enum.TryParse<Role>(role, false, out var parsed) || parsed.ToString() != role) return false;
        var now = Now;
        return await db.Users.AsNoTracking().AnyAsync(u => u.Id == userId && u.IsActive && !u.IsDeleted && !u.TwoFactorEnabled
            && u.Role == parsed && u.EmailVerified == emailVerified && (u.LockoutEnd == null || u.LockoutEnd <= now)
            && db.RefreshTokens.Any(t => t.Id == sessionId && t.UserId == u.Id && t.RevokedAt == null && t.ExpiresAt > now), ct);
    }
}
