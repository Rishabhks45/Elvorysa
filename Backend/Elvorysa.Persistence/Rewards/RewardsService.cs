using Elvorysa.Application.Rewards;
using Elvorysa.Application.Catalog;
using Elvorysa.Contracts;
using Elvorysa.Domain.Rewards;
using Elvorysa.Domain.Identity;
using Elvorysa.Persistence.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Text.Json;
using Role=Elvorysa.Domain.Identity.UserRole;

namespace Elvorysa.Persistence.Rewards;
public sealed class RewardsService(ElvorysaDbContext db,TimeProvider clock,IOptions<RewardsEngineOptions> options,IOptions<Elvorysa.Application.Payments.RazorpayCheckoutOptions> checkout):IRewardsService
{
    private DateTimeOffset Now=>clock.GetUtcNow();
    public RewardsAdminCapabilities Capabilities()=>new(options.Value.WalletAdjustmentsEnabled,options.Value.GiftCardIssuanceEnabled);
    private async Task<User> ActiveCustomer(Guid id,CancellationToken ct)=>
        await db.Users.SingleOrDefaultAsync(u=>u.Id==id&&u.Role==Role.Customer&&u.IsActive,ct)??throw new CatalogException("Active customer not found.",404);
    private async Task<LoyaltyCustomerDto> CustomerRow(User user,CancellationToken ct)
    {
        var points=await db.LoyaltyAccounts.AsNoTracking().SingleOrDefaultAsync(x=>x.UserId==user.Id,ct);
        var wallet=await db.Wallets.AsNoTracking().SingleOrDefaultAsync(x=>x.UserId==user.Id,ct);
        return new(user.Id,user.FirstName+" "+user.LastName,user.Email,points?.AvailablePoints??0,points?.LifetimePoints??0,wallet?.Balance??0,wallet?.IsActive??false);
    }
    public async Task<LoyaltyCustomerDto> AdjustWallet(WalletAdjustmentRequest input,Guid actor,CancellationToken ct)
    {
        if(!options.Value.WalletAdjustmentsEnabled)throw new CatalogException("Wallet adjustments are disabled.",409);
        if(input.Amount==0||input.Amount is < -100000m or >100000m||decimal.Round(input.Amount,2)!=input.Amount||input.RequestId==Guid.Empty||string.IsNullOrWhiteSpace(input.Reason)||input.Reason.Length>500)
            throw new CatalogException("Invalid wallet adjustment.");
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        await StockWriteLock.AcquireAsync(db,ct);
        var user=await ActiveCustomer(input.UserId,ct);
        var wallet=await db.Wallets.SingleOrDefaultAsync(x=>x.UserId==user.Id,ct);
        var key="admin-wallet:"+input.RequestId.ToString("N");
        var prior=await db.WalletTransactions.AsNoTracking().SingleOrDefaultAsync(x=>x.IdempotencyKey==key,ct);
        if(prior is not null)
        {
            if(wallet is null||prior.WalletId!=wallet.Id||prior.Amount!=input.Amount||prior.ReferenceId!=actor||prior.Description!=input.Reason.Trim())
                throw new CatalogException("Adjustment request ID was already used for a different operation.",409);
            var existing=await CustomerRow(user,ct);await tx.CommitAsync(ct);return existing;
        }
        if(wallet is null)
        {
            if(input.Amount<0)throw new CatalogException("Insufficient wallet balance.",409);
            wallet=new Wallet{UserId=user.Id,CreatedAt=Now,IsActive=true};db.Wallets.Add(wallet);
        }
        if(!wallet.IsActive)throw new CatalogException("Wallet is inactive.",409);
        var next=wallet.Balance+input.Amount;
        if(next<0||next>9999999999999999.99m)throw new CatalogException("Wallet balance outside supported range.",409);
        wallet.Balance=next;wallet.UpdatedAt=Now;
        db.WalletTransactions.Add(new WalletTransaction{WalletId=wallet.Id,Type=input.Amount>0?"Credit":"Debit",Amount=input.Amount,BalanceAfter=next,ReferenceType="AdminAdjustment",ReferenceId=actor,Description=input.Reason.Trim(),IdempotencyKey=key,CreatedAt=Now});
        db.UserActivityLogs.Add(new UserActivityLog{UserId=actor,EntityId=wallet.Id,EntityName="Wallet",Action="WalletAdjusted",CreatedAt=Now});
        await db.SaveChangesAsync(ct);var result=await CustomerRow(user,ct);await tx.CommitAsync(ct);return result;
    }
    public async Task<IssuedGiftCardDto> IssueGiftCard(IssueGiftCardRequest input,Guid actor,CancellationToken ct)
    {
        if(!options.Value.GiftCardIssuanceEnabled)throw new CatalogException("Gift card issuance is disabled.",409);
        var now=Now;
        if(input.RequestId==Guid.Empty||input.Amount is <1m or >100000m||decimal.Round(input.Amount,2)!=input.Amount||input.ExpiresAt<=now||input.ExpiresAt>now.AddYears(5)||string.IsNullOrWhiteSpace(input.Reason)||input.Reason.Length>500)
            throw new CatalogException("Invalid gift card amount, expiry or reason.");
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        await StockWriteLock.AcquireAsync(db,ct);
        var user=await ActiveCustomer(input.UserId,ct);
        // Same request cannot mint another card. A lost response must be investigated,
        // never regenerate or redisclose a bearer secret.
        if(await db.GiftCards.AnyAsync(x=>x.Id==input.RequestId,ct))throw new CatalogException("Issuance request already exists. Code cannot be recovered; review the gift card register.",409);
        var code=GiftCodeRules.Generate();
        var card=new GiftCard{Id=input.RequestId,CodeHash=GiftCodeRules.Hash(code),InitialAmount=input.Amount,RemainingAmount=input.Amount,ExpiresAt=input.ExpiresAt.ToUniversalTime(),Status="Active",CreatedAt=now};
        db.GiftCards.Add(card);
        db.GiftCardTransactions.Add(new GiftCardTransaction{GiftCardId=card.Id,UserId=user.Id,Amount=input.Amount,Type="Issue",IdempotencyKey="admin-gift:"+input.RequestId.ToString("N"),CreatedAt=now});
        // Keep the business reason in the internal audit, never the bearer secret.
        db.UserActivityLogs.Add(new UserActivityLog{UserId=actor,EntityId=card.Id,EntityName="GiftCard",Action="PromotionalGiftCardIssued",NewValues=JsonSerializer.Serialize(new{RecipientId=user.Id,Amount=input.Amount,Reason=input.Reason.Trim(),ExpiresAt=card.ExpiresAt}),CreatedAt=now});
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
        return new(card.Id,code,card.InitialAmount,card.ExpiresAt!.Value);
    }
    private static async Task<PageResult<T>> Page<T>(IQueryable<T> q,RewardsSearch s,CancellationToken ct)
        =>new(await q.Skip((s.Page-1)*s.PageSize).Take(s.PageSize).ToListAsync(ct),await q.CountAsync(ct),s.Page,s.PageSize);
    public async Task<CustomerRewardsDto> Balance(Guid actor,CancellationToken ct)
    {
        var wallet=await db.Wallets.AsNoTracking().SingleOrDefaultAsync(w=>w.UserId==actor,ct);
        var loyalty=await db.LoyaltyAccounts.AsNoTracking().SingleOrDefaultAsync(a=>a.UserId==actor,ct);
        return new(wallet?.Balance??0,wallet?.IsActive??false,loyalty?.AvailablePoints??0,loyalty?.LifetimePoints??0,checkout.Value.Enabled&&(checkout.Value.WalletRedemptionEnabled||checkout.Value.GiftCardRedemptionEnabled||checkout.Value.LoyaltyRedemptionEnabled));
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
                   select new HistoryRow{Id=t.Id,CreatedAt=t.CreatedAt,Kind="Wallet",Type=t.Type,Amount=t.Amount,Points=null,Description=t.ReferenceType=="AdminAdjustment"?"Manual wallet adjustment":t.Description,ReferenceId=t.ReferenceType=="AdminAdjustment"?null:t.ReferenceId};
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
              join w in db.Wallets.AsNoTracking() on u.Id equals w.UserId into wallets
              from w in wallets.DefaultIfEmpty()
              where u.Role==Role.Customer&&u.IsActive&&(term==""||(u.FirstName+" "+u.LastName).ToUpper().Contains(term)||u.Email.ToUpper().Contains(term))
              orderby u.FirstName,u.LastName,u.Id
              select new LoyaltyCustomerDto(u.Id,u.FirstName+" "+u.LastName,u.Email,a==null?0:a.AvailablePoints,a==null?0:a.LifetimePoints,w==null?0:w.Balance,w!=null&&w.IsActive);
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
            var existing=await CustomerRow(user,ct);await tx.CommitAsync(ct);return existing;
        }
        if(account is null){account=new LoyaltyAccount{UserId=user.Id,CreatedAt=Now};db.LoyaltyAccounts.Add(account);}
        var now=Now;
        var lots=await new LoyaltyLots(db,clock).Load(account,now,ct);
        if(input.Points<0&&account.AvailablePoints < -input.Points)throw new CatalogException("Insufficient loyalty points.",409);
        if(input.Points>0&&account.AvailablePoints>long.MaxValue-input.Points)throw new CatalogException("Points limit exceeded.",409);
        var transaction=new LoyaltyTransaction{LoyaltyAccountId=account.Id,Type="Adjustment",Points=input.Points,ReferenceType="AdminAdjustment",ReferenceId=actor,Description=input.Reason.Trim(),IdempotencyKey=key,CreatedAt=now};
        if(input.Points>0)
        {
            var days=options.Value.LoyaltyAdjustmentExpiryDays;
            if(days.HasValue&&days is not (>=1 and <=1825))throw new CatalogException("Invalid loyalty expiry configuration.",409);
            transaction.ExpiresAt=days.HasValue?now.AddDays(days.Value):null;
            db.LoyaltyPointLots.Add(new LoyaltyPointLot{LoyaltyAccountId=account.Id,SourceTransactionId=transaction.Id,OriginalPoints=input.Points,RemainingPoints=input.Points,CreatedAt=now,ExpiresAt=transaction.ExpiresAt});
        }
        else
        {
            var uses=LoyaltyLotRules.Consume(lots.Select(x=>new LoyaltyLotBalance(x.Id,x.RemainingPoints,x.CreatedAt,x.ExpiresAt)).ToArray(),-input.Points,now);
            foreach(var use in uses)lots.Single(x=>x.Id==use.Id).RemainingPoints-=use.Points;
        }
        account.AvailablePoints+=input.Points;account.UpdatedAt=now;
        // Manual corrections do not count as lifetime earned points.
        db.LoyaltyTransactions.Add(transaction);
        db.UserActivityLogs.Add(new UserActivityLog{UserId=actor,EntityId=account.Id,EntityName="LoyaltyAccount",Action="LoyaltyPointsAdjusted",CreatedAt=Now});
        await db.SaveChangesAsync(ct);var result=await CustomerRow(user,ct);await tx.CommitAsync(ct);return result;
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
