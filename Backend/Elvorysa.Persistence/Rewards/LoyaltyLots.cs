using Elvorysa.Application.Rewards;
using Elvorysa.Application.Catalog;
using Elvorysa.Domain.Rewards;
using Elvorysa.Persistence.Inventory;
using Microsoft.EntityFrameworkCore;
namespace Elvorysa.Persistence.Rewards;

public sealed class LoyaltyLots(ElvorysaDbContext db,TimeProvider clock)
{
    // Existing balances are carried forward as a nonexpiring opening lot, never
    // assigned a fictitious historical expiry. Subsequent credits have explicit terms.
    public async Task<List<LoyaltyPointLot>> Load(LoyaltyAccount account,DateTimeOffset now,CancellationToken ct)
    {
        var lots=await db.LoyaltyPointLots.Where(x=>x.LoyaltyAccountId==account.Id).ToListAsync(ct);
        if(lots.Count==0&&account.AvailablePoints>0)
        {
            var opening=new LoyaltyPointLot{LoyaltyAccountId=account.Id,OriginalPoints=account.AvailablePoints,RemainingPoints=account.AvailablePoints,CreatedAt=account.CreatedAt};
            lots.Add(opening);db.LoyaltyPointLots.Add(opening);
        }
        if(lots.Sum(x=>x.RemainingPoints)!=account.AvailablePoints)throw new CatalogException("Loyalty lot balance requires reconciliation.",409);
        foreach(var lot in lots.Where(x=>x.RemainingPoints>0&&x.ExpiresAt.HasValue&&x.ExpiresAt<=now))
        {
            var points=lot.RemainingPoints;lot.RemainingPoints=0;account.AvailablePoints-=points;account.UpdatedAt=now;
            db.LoyaltyTransactions.Add(new LoyaltyTransaction{LoyaltyAccountId=account.Id,Type="Expire",Points=-points,ReferenceType="PointLot",ReferenceId=lot.Id,IdempotencyKey="expire:"+lot.Id.ToString("N"),CreatedAt=now,Description="Point lot expired"});
        }
        return lots;
    }
    public async Task ExpireDue(CancellationToken ct)
    {
        var now=clock.GetUtcNow();
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        await StockWriteLock.AcquireAsync(db,ct);
        var ids=await db.LoyaltyPointLots.AsNoTracking().Where(x=>x.RemainingPoints>0&&x.ExpiresAt.HasValue&&x.ExpiresAt<=now)
            .Select(x=>x.LoyaltyAccountId).Distinct().OrderBy(x=>x).Take(50).ToArrayAsync(ct);
        foreach(var id in ids)
        {
            var account=await db.LoyaltyAccounts.SingleAsync(x=>x.Id==id,ct);
            await Load(account,now,ct);
        }
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
    }
}
