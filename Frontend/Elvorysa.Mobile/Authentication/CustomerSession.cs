using System.Net;
using Elvorysa.ApiClient;
using Elvorysa.Contracts;

namespace Elvorysa.Mobile.Authentication;

// Single session per app process. Only refresh credentials survive an app restart.
// All credential transitions share one gate, including logout and restore.
public sealed class CustomerSession(AuthApiClient auth, IRefreshCredentialStore storage, TimeProvider clock) : ISessionIdentitySource
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private AuthResponse? current;
    private bool restored;
    private SessionIdentity? identity;
    public SessionIdentity? Identity => Volatile.Read(ref identity);
    public UserProfileDto? User => Volatile.Read(ref current)?.User;
    public event Action? Changed;

    public async Task RestoreAsync(CancellationToken ct = default)
    {
        await gate.WaitAsync(ct);
        try
        {
            if (restored) return;
            await RefreshCoreAsync(ct);
            restored = true;
        }
        finally { gate.Release(); }
    }

    public Task LoginAsync(LoginRequest request, CancellationToken ct = default) =>
        SignInAsync(() => auth.LoginAsync(request, ct), ct);

    public Task RegisterAsync(RegisterRequest request, CancellationToken ct = default) =>
        SignInAsync(() => auth.RegisterAsync(request, ct), ct);

    public Task<MessageResponse> ForgotAsync(ForgotPasswordRequest request, CancellationToken ct = default) =>
        auth.ForgotPasswordAsync(request, ct);

    public Task<MessageResponse> ResetAsync(ResetPasswordRequest request, CancellationToken ct = default) =>
        auth.ResetPasswordAsync(request, ct);

    private async Task SignInAsync(Func<Task<AuthResponse>> signIn, CancellationToken ct)
    {
        await gate.WaitAsync(ct);
        try
        {
            if (current is not null) throw new InvalidOperationException("Sign out before switching accounts.");
            var response = await signIn();
            // A successful password sign-in replaces any previously locked local session.
            storage.Remove();
            await AcceptAsync(response);
            restored = true;
        }
        finally { gate.Release(); }
    }

    public async Task<string> GetAccessTokenAsync(CancellationToken ct = default, SessionIdentity? expected = null)
    {
        await gate.WaitAsync(ct);
        try
        {
            if (expected is not null && !ReferenceEquals(expected, Identity))
                throw new HttpRequestException("Session changed.", null, HttpStatusCode.Unauthorized);
            if (current is null && restored)
                throw new HttpRequestException("Sign in required.", null, HttpStatusCode.Unauthorized);
            if (current is null || current.AccessTokenExpiresAt <= clock.GetUtcNow().AddSeconds(30))
            {
                await RefreshCoreAsync(ct);
                restored = true;
            }
            if (expected is not null && !ReferenceEquals(expected, Identity))
                throw new HttpRequestException("Session changed.", null, HttpStatusCode.Unauthorized);
            return current?.AccessToken ?? throw new HttpRequestException("Sign in required.", null, HttpStatusCode.Unauthorized);
        }
        finally { gate.Release(); }
    }

    public async Task<bool> ConfigureBiometricsAsync(SessionIdentity owner,bool enabled,CancellationToken ct=default)
    {
        await gate.WaitAsync(ct);
        try
        {
            if(!ReferenceEquals(owner,Identity)||current is null)
                throw new UnauthorizedAccessException("Session changed.");
            if(storage is not IBiometricRefreshCredentialStore protectedStore)
                throw new InvalidOperationException("Biometric storage is unavailable.");
            return await protectedStore.ConfigureBiometricsAsync(enabled,current.RefreshToken,ct);
        }
        finally {gate.Release();}
    }

    public async Task UpdateProfileAsync(SessionIdentity owner, UserProfileDto profile, CancellationToken ct = default)
    {
        await gate.WaitAsync(ct);
        try
        {
            if (!ReferenceEquals(owner, Identity) || current is null || profile.Id != owner.UserId || profile.Role != UserRole.Customer)
                throw new HttpRequestException("Session changed.", null, HttpStatusCode.Unauthorized);
            Volatile.Write(ref current, current with { User = profile });
        }
        finally { gate.Release(); }
    }

    // A revoked/rejected access token must not leave a false signed-in UI.
    // Never replay a mutation, or clear a newer session/token because of a late response.
    public async Task RejectAccessTokenAsync(SessionIdentity owner, string? rejectedToken)
    {
        await gate.WaitAsync();
        try
        {
            if (ReferenceEquals(owner, Identity) && current is not null &&
                rejectedToken is not null && string.Equals(current.AccessToken, rejectedToken, StringComparison.Ordinal))
            { Clear(); restored = true; }
        }
        finally { gate.Release(); }
    }

    private async Task RefreshCoreAsync(CancellationToken ct)
    {
        var token = current?.RefreshToken ?? await storage.ReadAsync();
        if (string.IsNullOrWhiteSpace(token)) { Clear(); return; }
        if (current is not null && current.RefreshTokenExpiresAt <= clock.GetUtcNow())
        { Clear(); return; }
        try
        {
            // Do not cancel a rotation after it has been dispatched; persist the returned credential first.
            ct.ThrowIfCancellationRequested();
            var response = await auth.RefreshAsync(new RefreshTokenRequest(token), CancellationToken.None);
            if (Identity is { } previous && response.User.Id != previous.UserId)
            { Clear(); throw new UnauthorizedAccessException("Refreshed account identity changed."); }
            await AcceptAsync(response);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
        { Clear(); }
    }

    private async Task AcceptAsync(AuthResponse response)
    {
        if (response.User.Role != UserRole.Customer || response.User.Id == Guid.Empty)
        {
            try { await auth.LogoutAsync(response.AccessToken); }
            finally { Clear(); }
            throw new UnauthorizedAccessException("Only customer accounts can sign in to this app.");
        }
        if (string.IsNullOrWhiteSpace(response.AccessToken) || string.IsNullOrWhiteSpace(response.RefreshToken) ||
            response.AccessTokenExpiresAt <= clock.GetUtcNow() || response.RefreshTokenExpiresAt <= clock.GetUtcNow())
        { Clear(); throw new UnauthorizedAccessException("Invalid session credentials."); }
        try { await storage.WriteAsync(response.RefreshToken); }
        catch
        {
            Clear();
            throw;
        }
        var previous = Identity;
        Volatile.Write(ref current, response);
        if (previous?.UserId != response.User.Id)
        {
            Volatile.Write(ref identity, new SessionIdentity(response.User.Id));
            Changed?.Invoke();
        }
    }

    public async Task LogoutAsync(CancellationToken ct = default)
    {
        await gate.WaitAsync(ct);
        try
        {
            if (current is not null && current.AccessTokenExpiresAt <= clock.GetUtcNow())
                await RefreshCoreAsync(ct);
            if (current is not null)
            {
                try { await auth.LogoutAsync(current.AccessToken, false, ct); }
                catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized) { }
            }
            Clear();
            restored = true;
        }
        finally { gate.Release(); }
    }

    // Explicit local-only sign-out for offline use; remote revocation is not implied.
    public async Task ForgetDeviceSessionAsync()
    {
        await gate.WaitAsync();
        try { Clear(); restored = true; }
        finally { gate.Release(); }
    }

    private void Clear()
    {
        var previous = Identity;
        Volatile.Write(ref identity, null);
        Volatile.Write(ref current, null);
        try { storage.Remove(); }
        finally { if (previous is not null) Changed?.Invoke(); }
    }
}
