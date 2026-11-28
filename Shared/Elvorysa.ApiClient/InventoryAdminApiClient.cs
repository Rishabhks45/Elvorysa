using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Elvorysa.Contracts;

namespace Elvorysa.ApiClient;

public sealed class InventoryAdminApiClient(HttpClient http)
{
    private const string Base = "api/v1/admin/inventory";
    private static string Num(int value) => value.ToString(CultureInfo.InvariantCulture);
    public Task<PageResult<InventoryItemDto>> ListAsync(InventorySearch search, string token, CancellationToken ct = default) =>
        Send<PageResult<InventoryItemDto>>(HttpMethod.Get, CatalogQueryString.Build(("q", search.Query), ("brandId", search.BrandId?.ToString("D")), ("productId", search.ProductId?.ToString("D")), ("lowStockOnly", search.LowStockOnly.ToString()), ("isActive", search.IsActive?.ToString()), ("page", Num(search.Page)), ("pageSize", Num(search.PageSize))), token, null, ct);
    public Task<PageResult<InventoryItemDto>> LowStockAsync(InventorySearch search, string token, CancellationToken ct = default) =>
        Send<PageResult<InventoryItemDto>>(HttpMethod.Get, "/low-stock" + CatalogQueryString.Build(("q", search.Query), ("brandId", search.BrandId?.ToString("D")), ("productId", search.ProductId?.ToString("D")), ("page", Num(search.Page)), ("pageSize", Num(search.PageSize))), token, null, ct);
    public Task<InventoryItemDto> GetAsync(Guid variantId, string token, CancellationToken ct = default) =>
        Send<InventoryItemDto>(HttpMethod.Get, $"/{variantId:D}", token, null, ct);
    public Task<InventorySummaryDto> SummaryAsync(string token, CancellationToken ct = default) =>
        Send<InventorySummaryDto>(HttpMethod.Get, "/summary", token, null, ct);
    public Task<InventoryReportDto> ReportAsync(string token, CancellationToken ct = default) =>
        Send<InventoryReportDto>(HttpMethod.Get, "/reports/valuation", token, null, ct);
    public Task<PageResult<StockMovementDto>> HistoryAsync(StockHistorySearch search, string token, CancellationToken ct = default) =>
        Send<PageResult<StockMovementDto>>(HttpMethod.Get, "/transactions" + CatalogQueryString.Build(("variantId", search.VariantId?.ToString("D")), ("type", search.Type?.ToString()), ("from", search.From?.ToString("O", CultureInfo.InvariantCulture)), ("to", search.To?.ToString("O", CultureInfo.InvariantCulture)), ("page", Num(search.Page)), ("pageSize", Num(search.PageSize))), token, null, ct);
    public Task<StockMovementDto> AdjustAsync(Guid variantId, StockAdjustmentRequest input, string token, CancellationToken ct = default) =>
        Send<StockMovementDto>(HttpMethod.Post, $"/{variantId:D}/adjustments", token, input, ct);
    public async Task SetThresholdAsync(Guid variantId, StockThresholdRequest input, string token, CancellationToken ct = default)
    {
        using var request = Request(HttpMethod.Put, $"/{variantId:D}/threshold", token, input);
        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }
    private static HttpRequestMessage Request(HttpMethod method, string path, string token, object? input)
    {
        var request = new HttpRequestMessage(method, Base + path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (input is not null) request.Content = JsonContent.Create(input, input.GetType());
        return request;
    }
    private async Task<T> Send<T>(HttpMethod method, string path, string token, object? input, CancellationToken ct)
    {
        using var request = Request(method, path, token, input);
        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct) ?? throw new InvalidOperationException("Empty API response.");
    }
}
