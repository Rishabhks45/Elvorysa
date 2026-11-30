using System.Text.Json;
using Microsoft.JSInterop;
using Elvorysa.Contracts;

namespace Elvorysa.WebServer.Models;

public sealed class UiApiException(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}
public sealed record UiResponse(int Status, string Body);
public sealed class UiApi(IJSRuntime js)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    public async Task<T> Send<T>(string method, string path, object? body = null)
    {
        var response = await js.InvokeAsync<UiResponse>("elvorysaApi", method, path, body is null ? null : JsonSerializer.Serialize(body, Json));
        if (response.Status is < 200 or >= 300)
        {
            var message = response.Status switch { 401 => "Sign in required or invalid credentials.", 403 => "Access restricted.", 404 => "Record not found.", _ => $"Request failed ({response.Status})." };
            try
            {
                using var doc = JsonDocument.Parse(response.Body);
                foreach (var key in new[] { "detail", "message", "title" })
                    if (doc.RootElement.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String)
                    {
                        var text = value.GetString();
                        if (response.Status == 401 && string.Equals(text, "Unauthorized", StringComparison.OrdinalIgnoreCase)) break;
                        message = text ?? message;
                        break;
                    }
                if (doc.RootElement.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
                    message = string.Join(" ", errors.EnumerateObject().SelectMany(p => p.Value.EnumerateArray()).Select(v => v.GetString()));
            }
            catch (JsonException) { }
            throw new UiApiException(response.Status, message);
        }
        if (typeof(T) == typeof(bool) && string.IsNullOrWhiteSpace(response.Body)) return (T)(object)true;
        var envelope = JsonSerializer.Deserialize<ApiResponse<T>>(response.Body, Json);
        if (envelope is null || !envelope.Success || envelope.Data is null) throw new UiApiException(502, "Invalid API response.");
        return envelope.Data;
    }
    public Task<T> Get<T>(string path) => Send<T>("GET", "backend/" + path);
    public Task<T> Save<T>(string method, string path, object body) => Send<T>(method, "backend/" + path, body);
    public Task<bool> Delete(string path) => Send<bool>("DELETE", "backend/" + path);
    public static string Query(params (string Key, string? Value)[] pairs) => "?" + string.Join("&", pairs.Where(x => !string.IsNullOrWhiteSpace(x.Value)).Select(x => Uri.EscapeDataString(x.Key) + "=" + Uri.EscapeDataString(x.Value!)));
}
public sealed class UiSession(UiApi api)
{
    public UserProfileDto? User { get; private set; }
    public bool Ready { get; private set; }
    public bool Staff => User?.Role is Elvorysa.Contracts.UserRole.Admin or Elvorysa.Contracts.UserRole.BackofficeUser;
    public bool Admin => User?.Role == Elvorysa.Contracts.UserRole.Admin;
    public event Action? Changed;
    public async Task LoadAsync()
    {
        try { User = await api.Get<UserProfileDto>("auth/me"); }
        catch (UiApiException e) when (e.Status == 401) { User = null; }
        finally { Ready = true; Changed?.Invoke(); }
    }
    public async Task SignInAsync(string action, object input)
    {
        User = await api.Send<UserProfileDto>("POST", action, input);
        Ready = true; Changed?.Invoke();
    }
    public async Task SignOutAsync()
    {
        try { await api.Send<bool>("POST", "backend/auth/logout"); }
        catch (UiApiException e) when (e.Status == 401) { }
        User = null; Ready = true; Changed?.Invoke();
    }
}
