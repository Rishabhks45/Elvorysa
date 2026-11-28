using System.Net.Http.Json;
using Elvorysa.Contracts;

namespace Elvorysa.ApiClient;

public static class ApiResponseReader
{
    public static async Task<T> ReadDataAsync<T>(this HttpResponseMessage response, CancellationToken ct = default)
    {
        response.EnsureSuccessStatusCode();
        var envelope = await response.Content.ReadFromJsonAsync<ApiResponse<T>>(cancellationToken: ct);
        if (envelope is null || !envelope.Success || envelope.Data is null) throw new InvalidOperationException("Invalid API response.");
        return envelope.Data;
    }
    public static async Task<T> GetDataAsync<T>(this HttpClient http, string path, CancellationToken ct = default)
    {
        using var response = await http.GetAsync(path, ct);
        return await response.ReadDataAsync<T>(ct);
    }
}
