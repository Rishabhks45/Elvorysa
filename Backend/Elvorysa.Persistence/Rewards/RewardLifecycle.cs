using System.Text.Json;
using Elvorysa.Application.Payments;
using Elvorysa.Application.Rewards;
using Elvorysa.Domain.Orders;
using Elvorysa.Domain.Rewards;
using Microsoft.EntityFrameworkCore;
namespace Elvorysa.Persistence.Rewards;

// All mutations run in the caller's stock-write-locked transaction. A debit at
// placement reserves available credit; verified capture commits consumption by
// changing the order payment state, never by debiting a second time.
public static class RewardLifecycle
{
    private static GatewayConfigurationException Conflict(string message)=>new(message,409);
    public static bool Mixed(Order o)=>o.Wallet>0||o.GiftCardAmount>0||o.Loyalty>0;
    public static async Task<(Wallet? Wallet,GiftCard? Gift)> Funding(ElvorysaDbContext db,Guid user,decimal walletAmount,string? code,decimal giftAmount,DateTimeOffset now,CancellationToken ct)
    {
        if(walletAmount<0||giftAmount<0||decimal.Round(walletAmount,2)!=walletAmount||decimal.Round(giftAmount,2)!=giftAmount||
            walletAmount>100000m||giftAmount>100000m||giftAmount==0&&!string.IsNullOrWhiteSpace(code))throw Conflict("Invalid reward amount.");
        Wallet? wallet=null;GiftCard? gift=null;
        if(walletAmount>0)
            wallet=await db.Wallets.SingleOrDefaultAsync(x=>x.UserId==user&&x.IsActive&&x.Balance>=walletAmount,ct)??throw Conflict("Insufficient active wallet balance.");
        if(giftAmount>0)
        {
            string hash;
            try{hash=GiftCodeRules.Hash(code?.Trim()??"");}catch(ArgumentException){throw Conflict("Gift card unavailable.");}
            gift=await db.GiftCards.SingleOrDefaultAsync(x=>x.CodeHash==hash&&x.Status=="Active"&&x.ExpiresAt>now&&x.RemainingAmount>=giftAmount&&
                db.GiftCardTransactions.Any(t=>t.GiftCardId==x.Id&&t.Type=="Issue"&&t.UserId==user)&&
                !db.GiftCardTransactions.Any(t=>t.GiftCardId==x.Id&&t.Type=="Issue"&&t.UserId!=user),ct)??throw Conflict("Gift card unavailable.");
        }
        return (wallet,gift);
    }
    public static void Reserve(ElvorysaDbContext db,Order order,Wallet? wallet,GiftCard? gift,DateTimeOffset now)
    {
        if(order.Wallet>0)
        {
            if(wallet is null||wallet.UserId!=order.UserId||!wallet.IsActive||wallet.Balance<order.Wallet)throw Conflict("Wallet changed.");
            wallet.Balance-=order.Wallet;wallet.UpdatedAt=now;
            db.WalletTransactions.Add(new WalletTransaction{WalletId=wallet.Id,Amount=-order.Wallet,BalanceAfter=wallet.Balance,Type="Debit",ReferenceType="Order",ReferenceId=order.Id,IdempotencyKey="reserve:"+order.Id.ToString("N"),CreatedAt=now});
        }
        if(order.GiftCardAmount>0)
        {
            if(gift is null||gift.Status!="Active"||gift.ExpiresAt<=now||gift.RemainingAmount<order.GiftCardAmount)throw Conflict("Gift card changed.");
            gift.RemainingAmount-=order.GiftCardAmount;gift.UpdatedAt=now;
            if(gift.RemainingAmount==0)gift.Status="Redeemed";
            db.GiftCardTransactions.Add(new GiftCardTransaction{GiftCardId=gift.Id,UserId=order.UserId,OrderId=order.Id,Amount=-order.GiftCardAmount,Type="Redeem",IdempotencyKey="reserve:"+order.Id.ToString("N"),CreatedAt=now});
        }
    }
    public static TenderAllocationSnapshot Read(Order order,IReadOnlyList<OrderItem> items)
    {
        TenderAllocationSnapshot? snapshot;
        try{snapshot=JsonSerializer.Deserialize<TenderAllocationSnapshot>(order.TenderAllocationJson??"null");}
        catch(JsonException){throw Conflict("Invalid tender snapshot.");}
        if(snapshot is null||snapshot.Version!=1||snapshot.Lines is null||snapshot.Lines.Any(x=>x is null||x.Tender is null||x.Payable<0||x.Tender.Total!=x.Payable||x.Tender.Amounts().Any(v=>v<0||decimal.Round(v,2)!=v))||
            snapshot.Lines.Length!=items.Count+1||snapshot.Lines.Count(x=>x.OrderItemId==null&&x.Payable==order.Shipping)!=1||
            items.Any(l=>snapshot.Lines.Count(x=>x.OrderItemId==l.Id&&x.Payable==l.Total)!=1)||
            snapshot.Lines.Sum(x=>x.Tender.Gateway)!=order.GrandTotal||snapshot.Lines.Sum(x=>x.Tender.Wallet)!=order.Wallet||
            snapshot.Lines.Sum(x=>x.Tender.GiftCard)!=order.GiftCardAmount||snapshot.Lines.Sum(x=>x.Tender.Loyalty)!=order.Loyalty||
            (order.Loyalty>0)!=snapshot.LoyaltyAccountId.HasValue||(order.Wallet>0)!=snapshot.WalletId.HasValue||(order.GiftCardAmount>0)!=snapshot.GiftCardId.HasValue||
            Mixed(order)&&snapshot.Mode is not ("Test" or "Live"))
            throw Conflict("Tender allocation does not reconcile.");
        if(order.Loyalty>0)
        {
            if(snapshot.LoyaltyRate is not {} rate||rate<=0||snapshot.LoyaltyLots is not {Length:>0} uses||
                uses.Any(x=>x is null||x.Id==Guid.Empty||x.Points<=0)||uses.Select(x=>x.Id).Distinct().Count()!=uses.Length||
                LoyaltyRedemption.Points(order.Loyalty,rate)!=uses.Sum(x=>x.Points))
                throw Conflict("Loyalty source snapshot does not reconcile.");
            foreach(var line in snapshot.Lines)
            {
                var qty=line.OrderItemId.HasValue?items.Single(x=>x.Id==line.OrderItemId).Quantity:1;
                if(line.Units is null||line.Units.Length!=qty||line.Units.Any(u=>u is null||u.Amounts().Any(v=>v<0||decimal.Round(v,2)!=v)||u.Loyalty%rate!=0)||
                    RewardAllocationRules.Sum(line.Units)!=line.Tender)
                    throw Conflict("Loyalty unit tender snapshot does not reconcile.");
                if(line.OrderItemId.HasValue)
                {
                    for(int i=0;i<qty;i++)
                        if(line.Units[i].Gateway<0.01m||line.Units[i].Total!=CheckoutDiscountRules.RefundSlice(line.Payable,qty,i,1))
                            throw Conflict("Unit payment does not reconcile.");
                }
                else if(line.Tender.Loyalty!=0)throw Conflict("Points cannot fund delivery.");
            }
        }
        if(order.GrandTotal==0)
        {
            if(order.Loyalty!=0||order.Wallet+order.GiftCardAmount<=0)throw Conflict("Invalid internal payment.");
            foreach(var line in snapshot.Lines)
            {
                var qty=line.OrderItemId.HasValue?items.Single(x=>x.Id==line.OrderItemId).Quantity:1;
                if(line.Units is null||line.Units.Length!=qty||line.Units.Any(u=>u is null||u.Gateway!=0||u.Loyalty!=0||u.Amounts().Any(v=>v<0||decimal.Round(v,2)!=v))||RewardAllocationRules.Sum(line.Units)!=line.Tender)
                    throw Conflict("Internal payment allocation does not reconcile.");
                if(line.OrderItemId.HasValue)
                    for(int i=0;i<qty;i++)
                        if(line.Units[i].Total<=0||line.Units[i].Total!=CheckoutDiscountRules.RefundSlice(line.Payable,qty,i,1))throw Conflict("Internal payment unit does not reconcile.");
            }
        }
        return snapshot;
    }
    public static async Task<TenderAllocationSnapshot> Verify(ElvorysaDbContext db,Order order,string? mode,CancellationToken ct)
    {
        var items=await db.OrderItems.AsNoTracking().Where(x=>x.OrderId==order.Id).ToListAsync(ct);
        var snapshot=Read(order,items);var key="reserve:"+order.Id.ToString("N");
        if(mode is not null&&snapshot.Mode!=mode)throw Conflict("Reward payment mode changed.");
        if(order.Wallet>0&&!await db.Wallets.AnyAsync(w=>w.Id==snapshot.WalletId&&w.UserId==order.UserId,ct))throw Conflict("Original wallet missing.");
        if(order.Wallet>0&&!await db.WalletTransactions.AnyAsync(t=>t.IdempotencyKey==key&&t.WalletId==snapshot.WalletId&&t.ReferenceId==order.Id&&t.Amount==-order.Wallet,ct))
            throw Conflict("Wallet reservation missing.");
        if(order.GiftCardAmount>0&&!await db.GiftCardTransactions.AnyAsync(t=>t.IdempotencyKey==key&&t.GiftCardId==snapshot.GiftCardId&&t.OrderId==order.Id&&t.UserId==order.UserId&&t.Amount==-order.GiftCardAmount,ct))
            throw Conflict("Gift reservation missing.");
        var reservedPoints=snapshot.LoyaltyLots?.Sum(x=>x.Points)??0;
        if(order.Loyalty>0&&(!await db.LoyaltyAccounts.AnyAsync(a=>a.Id==snapshot.LoyaltyAccountId&&a.UserId==order.UserId,ct)||!await db.LoyaltyTransactions.AnyAsync(t=>t.IdempotencyKey==key&&t.LoyaltyAccountId==snapshot.LoyaltyAccountId&&t.ReferenceId==order.Id&&t.Points==-reservedPoints,ct)))throw Conflict("Loyalty reservation missing.");
        if(await db.LoyaltyTransactions.AnyAsync(t=>t.IdempotencyKey=="release:"+order.Id.ToString("N"),ct)||await db.WalletTransactions.AnyAsync(t=>t.IdempotencyKey=="release:"+order.Id.ToString("N"),ct)||await db.GiftCardTransactions.AnyAsync(t=>t.IdempotencyKey=="release:"+order.Id.ToString("N"),ct))throw Conflict("Reservation already released.");
        return snapshot;
    }
    public static async Task Restore(ElvorysaDbContext db,Order order,TenderAllocationSnapshot source,RewardTender tender,string key,DateTimeOffset now,CancellationToken ct)
    {
        if(tender.Wallet<0||tender.GiftCard<0||tender.Loyalty<0||tender.Loyalty>order.Loyalty||tender.Wallet>order.Wallet||tender.GiftCard>order.GiftCardAmount)throw Conflict("Invalid reward restoration.");
        if(tender.Loyalty>0)await LoyaltyRedemption.Restore(db,order,source,tender.Loyalty,key,now,ct);
        if(tender.Wallet>0)
        {
            var wallet=await db.Wallets.SingleOrDefaultAsync(w=>w.Id==source.WalletId&&w.UserId==order.UserId,ct)??throw Conflict("Original wallet missing.");
            if(await db.WalletTransactions.AnyAsync(t=>t.IdempotencyKey==key,ct))throw Conflict("Wallet restoration already posted.");
            if(wallet.Balance+tender.Wallet>9999999999999999.99m)throw Conflict("Wallet restoration exceeds balance limit.");
            wallet.Balance+=tender.Wallet;wallet.UpdatedAt=now;
            db.WalletTransactions.Add(new WalletTransaction{WalletId=wallet.Id,Amount=tender.Wallet,BalanceAfter=wallet.Balance,Type="Refund",ReferenceType="Order",ReferenceId=order.Id,IdempotencyKey=key,CreatedAt=now});
        }
        if(tender.GiftCard>0)
        {
            var gift=await db.GiftCards.SingleOrDefaultAsync(g=>g.Id==source.GiftCardId,ct)??throw Conflict("Original gift card missing.");
            if(gift.Status=="Cancelled"||gift.RemainingAmount+tender.GiftCard>gift.InitialAmount||await db.GiftCardTransactions.AnyAsync(t=>t.IdempotencyKey==key,ct))
                throw Conflict("Original gift card requires manual review.");
            gift.RemainingAmount+=tender.GiftCard;gift.UpdatedAt=now;
            // Restore even expired credit for reconciliation, but never extend its validity.
            gift.Status=gift.ExpiresAt<=now?"Expired":"Active";
            db.GiftCardTransactions.Add(new GiftCardTransaction{GiftCardId=gift.Id,UserId=order.UserId,OrderId=order.Id,Amount=tender.GiftCard,Type="Refund",IdempotencyKey=key,CreatedAt=now});
        }
    }
}
