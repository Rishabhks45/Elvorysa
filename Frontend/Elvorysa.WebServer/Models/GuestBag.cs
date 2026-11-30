using Elvorysa.Contracts;
using Microsoft.JSInterop;

namespace Elvorysa.WebServer.Models;
public sealed record GuestBagItem(Guid VariantId, string Slug, int Quantity);
public static class GuestBag
{
    private const string Key = "elvorysa.guestBag.v1";
    public static async Task<GuestBagItem[]> Read(IJSRuntime js)
    {
        var raw = await js.InvokeAsync<string?>("sessionStorage.getItem", Key);
        if (string.IsNullOrEmpty(raw) || raw.Length > 16000)
            return[];
        try
        {
            return (System.Text.Json.JsonSerializer.Deserialize<GuestBagItem[]>(raw, UiApi.Json) ?? []).Where(x => x is not null && x.VariantId != Guid.Empty && x.Quantity is >= 1 and <= 20 && x.Slug is { Length: > 0 and <= 220 }).DistinctBy(x => x.VariantId).Take(50).ToArray();
        }
        catch (System.Text.Json.JsonException)
        {
            return[];
        }
    }

    public static async Task Set(IJSRuntime js, Guid id, string slug, int quantity, int available, bool increment = false)
    {
        var rows = (await Read(js)).ToList();
        var old = rows.SingleOrDefault(x => x.VariantId == id);
        if (increment)
            quantity += (old?.Quantity ?? 0);
        if (quantity < 0 || quantity > 20 || quantity > available && quantity > 0)
            throw new UiApiException(409, "Requested stock unavailable.");
        if (old is not null)
            rows.Remove(old);
        if (quantity > 0)
        {
            if (rows.Count >= 50)
                throw new UiApiException(409, "Maximum 50 SKUs per bag.");
            rows.Add(new(id, slug, quantity));
        }

        await js.InvokeVoidAsync("sessionStorage.setItem", Key, System.Text.Json.JsonSerializer.Serialize(rows, UiApi.Json));
    }

    public static async Task<CustomerCartDto> Preview(IJSRuntime js, UiApi api)
    {
        var result = new List<CartLineDto>();
        foreach (var row in await Read(js))
        {
            try
            {
                var p = await api.Get<PublicProductDetail>("products/" + Uri.EscapeDataString(row.Slug));
                var v = p.Variants.SingleOrDefault(x => x.Id == row.VariantId);
                if (v is not null)
                {
                    result.Add(new(v.Id, p.Id, p.Name, p.Slug, v.Sku, v.SellingPrice, row.Quantity, v.AvailableQuantity, v.AvailableQuantity >= row.Quantity, p.Images.FirstOrDefault(x => x.VariantSku == v.Sku)?.ImageUrl ?? p.Images.FirstOrDefault(x => x.IsPrimary)?.ImageUrl, p.Brand));
                    continue;
                }
            }
            catch (UiApiException ex)when (ex.Status == 404)
            {
            }

            result.Add(new(row.VariantId, Guid.Empty, "Unavailable product", row.Slug, "", null, row.Quantity, 0, false));
        }

        return new(null, result, result.Where(x => x.IsAvailable).Sum(x => x.UnitPrice!.Value * x.Quantity));
    }

    public static async Task<int> Merge(IJSRuntime js, UiApi api)
    {
        var rows = await Read(js);
        if (rows.Length == 0)
            return 0;
        var result = await api.Save<GuestCartMergeResult>("POST", "shopping/cart/merge", new MergeGuestCartRequest(rows.Select(x => new CheckoutLine(x.VariantId, x.Quantity)).ToArray()));
        await js.InvokeVoidAsync("sessionStorage.removeItem", Key);
        api.NotifyShoppingChanged();
        return result.SkippedVariants.Length;
    }
}
