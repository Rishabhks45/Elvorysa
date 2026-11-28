using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using Elvorysa.Domain.Settings;
using Elvorysa.Domain.Identity;
using Elvorysa.Persistence.Inventory;
using Microsoft.EntityFrameworkCore;
namespace Elvorysa.Persistence.Payments;
public sealed class StoreConfiguration(ElvorysaDbContext db,TimeProvider clock):IStoreConfiguration
{
    private DateTimeOffset Now=>clock.GetUtcNow();
    private static string Name(string? v){v=v?.Trim();if(string.IsNullOrWhiteSpace(v)||v.Length>100||v.Any(char.IsControl))throw new GatewayConfigurationException("Name is required (maximum 100 characters).");return v;}
    private static bool Money(decimal x)=>x>=0&&x<=9999999999999999.99m&&decimal.Round(x,2)==x;
    public async Task<IReadOnlyList<TaxRateDto>> Taxes(bool activeOnly,CancellationToken ct)=>await db.TaxRates.AsNoTracking().Where(x=>!activeOnly||x.IsActive).OrderBy(x=>x.Name).Select(x=>new TaxRateDto(x.Id,x.Name,x.Rate,x.IsActive)).ToListAsync(ct);
    public async Task<IReadOnlyList<ShippingMethodDto>> Shipping(CancellationToken ct)=>await db.ShippingMethods.AsNoTracking().OrderBy(x=>x.Name).Select(x=>new ShippingMethodDto(x.Id,x.Name,x.Charge,x.FreeShippingThreshold,x.EstimatedDays,x.IsActive)).ToListAsync(ct);
    public async Task<TaxRateDto> SaveTax(Guid? id,TaxRateInput input,Guid actor,CancellationToken ct)
    {
        var name=Name(input.Name);if(input.Rate<0||input.Rate>100||decimal.Round(input.Rate,4)!=input.Rate)throw new GatewayConfigurationException("Invalid tax percentage.");
        await using var tx=await db.Database.BeginTransactionAsync(ct);await StockWriteLock.AcquireAsync(db,ct);
        if(await db.TaxRates.IgnoreQueryFilters().AnyAsync(x=>x.Name==name&&x.Id!=id,ct))throw new GatewayConfigurationException("Tax name already exists.",409);
        var row=id.HasValue?await db.TaxRates.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new GatewayConfigurationException("Tax rate not found.",404):new TaxRate{CreatedBy=actor,CreatedAt=Now};
        if(!id.HasValue)db.TaxRates.Add(row);
        row.Name=name;row.Rate=input.Rate;row.IsActive=input.IsActive;row.UpdatedBy=actor;row.UpdatedAt=Now;
        db.UserActivityLogs.Add(new UserActivityLog{UserId=actor,EntityId=row.Id,EntityName="TaxRate",Action="Saved",CreatedAt=Now});
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return new(row.Id,row.Name,row.Rate,row.IsActive);
    }
    public async Task<ShippingMethodDto> SaveShipping(Guid? id,ShippingMethodInput input,Guid actor,CancellationToken ct)
    {
        var name=Name(input.Name);if(!Money(input.Charge)||input.FreeShippingThreshold.HasValue&&!Money(input.FreeShippingThreshold.Value)||input.EstimatedDays is <0 or >365)throw new GatewayConfigurationException("Invalid delivery charges or estimated days.");
        await using var tx=await db.Database.BeginTransactionAsync(ct);await StockWriteLock.AcquireAsync(db,ct);
        if(await db.ShippingMethods.IgnoreQueryFilters().AnyAsync(x=>x.Name==name&&x.Id!=id,ct))throw new GatewayConfigurationException("Shipping method name already exists.",409);
        var row=id.HasValue?await db.ShippingMethods.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new GatewayConfigurationException("Shipping method not found.",404):new ShippingMethod{CreatedBy=actor,CreatedAt=Now};
        if(!id.HasValue)db.ShippingMethods.Add(row);
        row.Name=name;row.Charge=input.Charge;row.FreeShippingThreshold=input.FreeShippingThreshold;row.EstimatedDays=input.EstimatedDays;row.IsActive=input.IsActive;row.UpdatedBy=actor;row.UpdatedAt=Now;
        db.UserActivityLogs.Add(new UserActivityLog{UserId=actor,EntityId=row.Id,EntityName="ShippingMethod",Action="Saved",CreatedAt=Now});
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return new(row.Id,row.Name,row.Charge,row.FreeShippingThreshold,row.EstimatedDays,row.IsActive);
    }
}
