using System.Net;
using Elvorysa.ApiClient;
using Elvorysa.Contracts;
using Microsoft.Maui.Storage;

namespace Elvorysa.Mobile.Authentication;

// Single session per app process. Only refresh credentials survive an app restart.
// All credential transitions share one gate, including logout and restore.
public sealed class CustomerSession(AuthApiClient auth) : ISessionIdentitySource
{
    private const string StorageKey = "elvorysa.customer.refresh.v1";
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
            await AcceptAsync(await signIn());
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
            if (current is null || current.AccessTokenExpiresAt <= DateTimeOffset.UtcNow.AddSeconds(30))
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

    private async Task RefreshCoreAsync(CancellationToken ct)
    {
        var token = current?.RefreshToken ?? await SecureStorage.Default.GetAsync(StorageKey);
        if (string.IsNullOrWhiteSpace(token)) { Clear(); return; }
        if (current is not null && current.RefreshTokenExpiresAt <= DateTimeOffset.UtcNow)
        { Clear(); return; }
        try
        {
            // Do not cancel a rotation after it has been dispatched; persist the returned credential first.
            ct.ThrowIfCancellationRequested();
            await AcceptAsync(await auth.RefreshAsync(new RefreshTokenRequest(token), CancellationToken.None));
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
        { Clear(); }
    }

    private async Task AcceptAsync(AuthResponse response)
    {
        if (response.User.Role != UserRole.Customer)
        {
            try { await auth.LogoutAsync(response.AccessToken); }
            finally { Clear(); }
            throw new UnauthorizedAccessException("Only customer accounts can sign in to this app.");
        }
        try { await SecureStorage.Default.SetAsync(StorageKey, response.RefreshToken); }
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
            if (current is not null && current.AccessTokenExpiresAt <= DateTimeOffset.UtcNow)
                await RefreshCoreAsync(ct);
            if (current is not null) await auth.LogoutAsync(current.AccessToken, false, ct);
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
        try { SecureStorage.Default.Remove(StorageKey); }
        finally { if (previous is not null) Changed?.Invoke(); }
    }
}
