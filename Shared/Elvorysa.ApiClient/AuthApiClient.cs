using System.Net.Http.Headers;
using System.Net.Http.Json;
using Elvorysa.Contracts;

namespace Elvorysa.ApiClient;

// Shared transport only: host apps own secure token storage and coordinate
// refresh requests. No tokens in HttpClient.DefaultRequestHeaders or URLs.
public sealed class AuthApiClient(HttpClient http)
{
    public Task<AuthResponse> RegisterAsync(RegisterRequest value, CancellationToken ct = default) => PostAsync<RegisterRequest, AuthResponse>("register", value, ct);
    public Task<AuthResponse> LoginAsync(LoginRequest value, CancellationToken ct = default) => PostAsync<LoginRequest, AuthResponse>("login", value, ct);
    public Task<AuthResponse> RefreshAsync(RefreshTokenRequest value, CancellationToken ct = default) => PostAsync<RefreshTokenRequest, AuthResponse>("refresh-token", value, ct);
    public Task<MessageResponse> ForgotPasswordAsync(ForgotPasswordRequest value, CancellationToken ct = default) => PostAsync<ForgotPasswordRequest, MessageResponse>("forgot-password", value, ct);
    public Task<MessageResponse> ResetPasswordAsync(ResetPasswordRequest value, CancellationToken ct = default) => PostAsync<ResetPasswordRequest, MessageResponse>("reset-password", value, ct);

    public async Task<UserProfileDto> GetProfileAsync(string accessToken, CancellationToken ct = default)
    {
        using var request = Authorized(HttpMethod.Get, "me", accessToken);
        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<UserProfileDto>(cancellationToken: ct) ?? throw new InvalidOperationException("Empty API response.");
    }
    public async Task LogoutAsync(string accessToken, bool allSessions = false, CancellationToken ct = default)
    {
        using var request = Authorized(HttpMethod.Post, allSessions ? "logout-all" : "logout", accessToken);
        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }
    public async Task RevokeUserSessionsAsync(Guid userId, string accessToken, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"api/v1/admin/auth/users/{userId:D}/revoke-sessions");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }
    private async Task<TResponse> PostAsync<TRequest, TResponse>(string path, TRequest value, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("api/v1/auth/" + path, value, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken: ct) ?? throw new InvalidOperationException("Empty API response.");
    }
    private static HttpRequestMessage Authorized(HttpMethod method, string path, string accessToken)
    {
        var request = new HttpRequestMessage(method, "api/v1/auth/" + path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return request;
    }
}
