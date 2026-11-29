using Elvorysa.Application.Rewards;
using Elvorysa.Application.Catalog;
using Elvorysa.Contracts;
using Elvorysa.Domain.Rewards;
using Elvorysa.Domain.Identity;
using Elvorysa.Persistence.Inventory;
using Microsoft.EntityFrameworkCore;
using Role=Elvorysa.Domain.Identity.UserRole;

namespace Elvorysa.Persistence.Rewards;
public sealed class RewardsService(ElvorysaDbContext db,TimeProvider clock):IRewardsService
{
    private DateTimeOffset Now=>clock.GetUtcNow();
    private static async Task<PageResult<T>> Page<T>(IQueryable<T> q,RewardsSearch s,CancellationToken ct)
        =>new(await q.Skip((s.Page-1)*s.PageSize).Take(s.PageSize).ToListAsync(ct),await q.CountAsync(ct),s.Page,s.PageSize);
    public async Task<CustomerRewardsDto> Balance(Guid actor,CancellationToken ct)
    {
        var wallet=await db.Wallets.AsNoTracking().SingleOrDefaultAsync(w=>w.UserId==actor,ct);
        var loyalty=await db.LoyaltyAccounts.AsNoTracking().SingleOrDefaultAsync(a=>a.UserId==actor,ct);
        return new(wallet?.Balance??0,wallet?.IsActive??false,loyalty?.AvailablePoints??0,loyalty?.LifetimePoints??0,false);
    }
    private sealed class HistoryRow
    {
        public Guid Id{get;set;}
        public DateTimeOffset CreatedAt{get;set;}
        public string Kind{get;set;}="";
        public string Type{get;set;}="";
        public decimal? Amount{get;set;}
        public long? Points{get;set;}
        public string? Description{get;set;}
        public Guid? ReferenceId{get;set;}
    }
    public async Task<PageResult<RewardHistoryDto>> History(Guid actor,RewardsSearch s,CancellationToken ct)
    {
        var wallet=from t in db.WalletTransactions.AsNoTracking() join w in db.Wallets.AsNoTracking() on t.WalletId equals w.Id where w.UserId==actor
                   select new HistoryRow{Id=t.Id,CreatedAt=t.CreatedAt,Kind="Wallet",Type=t.Type,Amount=t.Amount,Points=null,Description=t.Description,ReferenceId=t.ReferenceId};
        var loyalty=from t in db.LoyaltyTransactions.AsNoTracking() join a in db.LoyaltyAccounts.AsNoTracking() on t.LoyaltyAccountId equals a.Id where a.UserId==actor
                    select new HistoryRow{Id=t.Id,CreatedAt=t.CreatedAt,Kind="Loyalty",Type=t.Type,Amount=null,Points=t.Points,Description=t.ReferenceType=="AdminAdjustment"?"Manual points correction":t.Description,ReferenceId=t.ReferenceType=="AdminAdjustment"?null:t.ReferenceId};
        var gifts=db.GiftCardTransactions.AsNoTracking().Where(t=>t.UserId==actor)
            .Select(t=>new HistoryRow{Id=t.Id,CreatedAt=t.CreatedAt,Kind="Gift card",Type=t.Type,Amount=t.Amount,Points=null,Description=null,ReferenceId=t.OrderId});
        var q=wallet.Concat(loyalty).Concat(gifts);
        var count=await q.CountAsync(ct);
        var rows=await q.OrderByDescending(x=>x.CreatedAt).ThenBy(x=>x.Kind).ThenBy(x=>x.Id).Skip((s.Page-1)*s.PageSize).Take(s.PageSize).ToListAsync(ct);
        return new(rows.Select(x=>new RewardHistoryDto(x.Id,x.CreatedAt,x.Kind,x.Type,x.Amount,x.Points,x.Description,x.ReferenceId)).ToArray(),count,s.Page,s.PageSize);
    }
    public Task<PageResult<LoyaltyCustomerDto>> Customers(RewardsSearch s,CancellationToken ct)
    {
        var term=s.Query?.Trim().ToUpperInvariant()??"";
        var q=from u in db.Users.AsNoTracking()
              join a in db.LoyaltyAccounts.AsNoTracking() on u.Id equals a.UserId into accounts
              from a in accounts.DefaultIfEmpty()
              where u.Role==Role.Customer&&u.IsActive&&(term==""||(u.FirstName+" "+u.LastName).ToUpper().Contains(term)||u.Email.ToUpper().Contains(term))
              orderby u.FirstName,u.LastName,u.Id
              select new LoyaltyCustomerDto(u.Id,u.FirstName+" "+u.LastName,u.Email,a==null?0:a.AvailablePoints,a==null?0:a.LifetimePoints);
        return Page(q,s,ct);
    }
    public async Task<LoyaltyCustomerDto> Adjust(LoyaltyAdjustmentRequest input,Guid actor,CancellationToken ct)
    {
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        await StockWriteLock.AcquireAsync(db,ct);
        var user=await db.Users.SingleOrDefaultAsync(u=>u.Id==input.UserId&&u.Role==Role.Customer&&u.IsActive,ct)??throw new CatalogException("Active customer not found.",404);
        var account=await db.LoyaltyAccounts.SingleOrDefaultAsync(x=>x.UserId==user.Id,ct);
        var key="admin-adjust:"+input.RequestId.ToString("N");
        var prior=await db.LoyaltyTransactions.AsNoTracking().SingleOrDefaultAsync(x=>x.IdempotencyKey==key,ct);
        if(prior is not null)
        {
            if(account is null||prior.LoyaltyAccountId!=account.Id||prior.Points!=input.Points||prior.ReferenceId!=actor||prior.Description!=input.Reason.Trim())
                throw new CatalogException("Adjustment request ID was already used for a different operation.",409);
            await tx.CommitAsync(ct);return new(user.Id,user.FirstName+" "+user.LastName,user.Email,account.AvailablePoints,account.LifetimePoints);
        }
        if(account is null){account=new LoyaltyAccount{UserId=user.Id,CreatedAt=Now};db.LoyaltyAccounts.Add(account);}
        if(input.Points<0&&account.AvailablePoints < -input.Points)throw new CatalogException("Insufficient loyalty points.",409);
        if(input.Points>0&&account.AvailablePoints>long.MaxValue-input.Points)throw new CatalogException("Points limit exceeded.",409);
        account.AvailablePoints+=input.Points;account.UpdatedAt=Now;
        // Lifetime points represent earned points; manual corrections do not count as earnings.
        db.LoyaltyTransactions.Add(new LoyaltyTransaction{LoyaltyAccountId=account.Id,Type="Adjustment",Points=input.Points,ReferenceType="AdminAdjustment",ReferenceId=actor,Description=input.Reason.Trim(),IdempotencyKey=key,CreatedAt=Now});
        db.UserActivityLogs.Add(new UserActivityLog{UserId=actor,EntityId=account.Id,EntityName="LoyaltyAccount",Action="LoyaltyPointsAdjusted",CreatedAt=Now});
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
        return new(user.Id,user.FirstName+" "+user.LastName,user.Email,account.AvailablePoints,account.LifetimePoints);
    }
    public Task<PageResult<GiftCardAdminDto>> GiftCards(RewardsSearch s,CancellationToken ct)
    {
        var term=s.Query?.Trim().ToUpperInvariant()??"";
        return Page(db.GiftCards.AsNoTracking().Where(x=>term==""||x.Status.ToUpper().Contains(term))
            .OrderByDescending(x=>x.CreatedAt).ThenBy(x=>x.Id)
            .Select(x=>new GiftCardAdminDto(x.Id,x.InitialAmount,x.RemainingAmount,x.ExpiresAt,x.Status,x.CreatedAt)),s,ct);
    }
    public Task<PageResult<RewardHistoryDto>> GiftHistory(Guid id,RewardsSearch s,CancellationToken ct)
        =>Page(db.GiftCardTransactions.AsNoTracking().Where(x=>x.GiftCardId==id)
            .OrderByDescending(x=>x.CreatedAt).ThenBy(x=>x.Id)
            .Select(x=>new RewardHistoryDto(x.Id,x.CreatedAt,"Gift card",x.Type,x.Amount,null,null,x.OrderId)),s,ct);
}
