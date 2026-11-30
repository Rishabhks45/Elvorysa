using Elvorysa.Contracts;
using Elvorysa.Mobile.Authentication;
using Elvorysa.Mobile.Services;

namespace Elvorysa.Mobile.State;

public sealed record CatalogMasterSnapshot(CategoryDto[] Categories, BrandDto[] Brands);

// Public masters can be reused across accounts. Browsing history is kept only in memory
// and cleared on every account change, including guest-to-customer transitions.
public sealed class CatalogState : IDisposable
{
    private readonly ICatalogApi api;
    private readonly ISessionIdentitySource session;
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly object sync = new();
    private CatalogMasterSnapshot? masters;
    private DateTimeOffset loadedAt;
    private readonly List<ProductDto> recent = [];
    private readonly List<PublicProductDetail> comparison = [];
    private SessionIdentity? owner;
    public CatalogState(ICatalogApi api, ISessionIdentitySource session)
    {
        this.api = api; this.session = session; owner = session.Identity;
        session.Changed += Reset;
    }
    private void EnsureOwner()
    {
        if (!ReferenceEquals(owner, session.Identity))
        {
            owner = session.Identity; recent.Clear(); comparison.Clear();
        }
    }
    private void Reset() { lock (sync) EnsureOwner(); }
    public ProductDto[] Recent { get { lock (sync) { EnsureOwner(); return recent.ToArray(); } } }
    public PublicProductDetail[] Comparison { get { lock (sync) { EnsureOwner(); return comparison.ToArray(); } } }
    public void RecordView(PublicProductDetail product, SessionIdentity? expectedOwner)
    {
        lock (sync)
        {
            EnsureOwner();
            if (!ReferenceEquals(owner, expectedOwner)) return;
            recent.RemoveAll(x => x.Id == product.Id);
            recent.Insert(0, new(product.Id, product.Name, product.Slug, product.Brand,
                product.Variants.Select(v => new ProductVariantDto(v.Id, v.Sku, v.Mrp, v.SellingPrice, v.AvailableQuantity)).ToArray(),
                product.Images.FirstOrDefault(x => x.IsPrimary)?.ImageUrl ?? product.Images.FirstOrDefault()?.ImageUrl));
            if (recent.Count > 20) recent.RemoveAt(20);
        }
    }
    public bool AddComparison(PublicProductDetail product, SessionIdentity? expectedOwner)
    {
        lock (sync)
        {
            EnsureOwner();
            if (!ReferenceEquals(owner, expectedOwner)) return false;
            if (comparison.Any(x => x.Id == product.Id)) return true;
            if (comparison.Count >= 4) return false;
            comparison.Add(product); return true;
        }
    }
    public void RemoveComparison(Guid id) { lock (sync) { EnsureOwner(); comparison.RemoveAll(x => x.Id == id); } }
    public void ClearComparison() { lock (sync) { EnsureOwner(); comparison.Clear(); } }
    public async Task<CatalogMasterSnapshot> MastersAsync(bool force = false, CancellationToken ct = default)
    {
        await gate.WaitAsync(ct);
        try
        {
            if (!force && masters is not null && DateTimeOffset.UtcNow - loadedAt < TimeSpan.FromMinutes(5)) return masters;
            var categories = api.CategoriesAsync(ct); var brands = api.BrandsAsync(ct);
            await Task.WhenAll(categories, brands);
            masters = new(await categories, await brands); loadedAt = DateTimeOffset.UtcNow;
            return masters;
        }
        finally { gate.Release(); }
    }
    public void Dispose() => session.Changed -= Reset;
}
