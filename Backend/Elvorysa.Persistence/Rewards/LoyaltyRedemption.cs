using Elvorysa.Application.Payments;
using Elvorysa.Application.Rewards;
using Elvorysa.Domain.Orders;
using Elvorysa.Domain.Rewards;
using Microsoft.EntityFrameworkCore;
namespace Elvorysa.Persistence.Rewards;

public static class LoyaltyRedemption
{
    private static GatewayConfigurationException Conflict(string message)=>new(message,409);
    public static async Task<decimal> Validate(ElvorysaDbContext db,Guid actor,long points,RazorpayCheckoutOptions options,DateTimeOffset now,CancellationToken ct)
    {
        if(points==0)return 0;
        if(!options.LoyaltyRedemptionEnabled||options.LoyaltyRupeesPerPoint is not (>0 and <=100)||points is <1 or >1000000)
            throw Conflict("Loyalty redemption is disabled or amount is invalid.");
        var value=RewardAllocationRules.RedemptionValue(points,options.LoyaltyRupeesPerPoint.Value);
        if(value>100000m)throw Conflict("Loyalty redemption limit exceeded.");
        var account=await db.LoyaltyAccounts.AsNoTracking().SingleOrDefaultAsync(a=>a.UserId==actor,ct)??throw Conflict("No loyalty balance.");
        var lots=await db.LoyaltyPointLots.AsNoTracking().Where(x=>x.LoyaltyAccountId==account.Id).ToListAsync(ct);
        var available=lots.Count==0?account.AvailablePoints:lots.Where(x=>!x.ExpiresAt.HasValue||x.ExpiresAt>now).Sum(x=>x.RemainingPoints);
        if(lots.Count!=0&&lots.Sum(x=>x.RemainingPoints)!=account.AvailablePoints||available<points)throw Conflict("Insufficient or unreconciled loyalty balance.");
        return value;
    }
    public static async Task<(Guid AccountId,LoyaltyLotUse[] Lots)> Reserve(ElvorysaDbContext db,Order order,long points,TimeProvider clock,CancellationToken ct)
    {
        var account=await db.LoyaltyAccounts.SingleOrDefaultAsync(a=>a.UserId==order.UserId,ct)??throw Conflict("Loyalty balance missing.");
        var now=clock.GetUtcNow();var lots=await new LoyaltyLots(db,clock).Load(account,now,ct);
        var uses=LoyaltyLotRules.Consume(lots.Select(x=>new LoyaltyLotBalance(x.Id,x.RemainingPoints,x.CreatedAt,x.ExpiresAt)).ToArray(),points,now);
        foreach(var use in uses)lots.Single(x=>x.Id==use.Id).RemainingPoints-=use.Points;
        account.AvailablePoints-=points;account.UpdatedAt=now;
        db.LoyaltyTransactions.Add(new LoyaltyTransaction{LoyaltyAccountId=account.Id,Type="Redeem",Points=-points,ReferenceType="Order",ReferenceId=order.Id,IdempotencyKey="reserve:"+order.Id.ToString("N"),CreatedAt=now,Description="Order point reservation"});
        return (account.Id,uses);
    }
    public static long Points(decimal value,decimal rate)
    {
        if(rate<=0||value<0||value%rate!=0||value/rate>long.MaxValue)throw Conflict("Invalid historical point conversion.");
        return (long)(value/rate);
    }
    public static async Task Restore(ElvorysaDbContext db,Order order,TenderAllocationSnapshot source,decimal amount,string key,DateTimeOffset now,CancellationToken ct)
    {
        if(source.LoyaltyRate is not {} rate||source.LoyaltyLots is null||!source.LoyaltyAccountId.HasValue)throw Conflict("Original point reservation missing.");
        var count=Points(amount,rate);
        var account=await db.LoyaltyAccounts.SingleOrDefaultAsync(x=>x.Id==source.LoyaltyAccountId&&x.UserId==order.UserId,ct)??throw Conflict("Original loyalty account missing.");
        if(await db.LoyaltyTransactions.AnyAsync(x=>x.IdempotencyKey==key,ct))throw Conflict("Point restoration already posted.");
        var prior=await db.LoyaltyTransactions.Where(x=>x.LoyaltyAccountId==account.Id&&x.ReferenceType=="RewardRestoration"&&x.ReferenceId==order.Id&&x.Points>0).SumAsync(x=>x.Points,ct);
        if(prior<0||count>source.LoyaltyLots.Sum(x=>x.Points)-prior)throw Conflict("Point restoration exceeds original reservation.");
        var ids=source.LoyaltyLots.Select(x=>x.Id).ToArray();
        var lots=await db.LoyaltyPointLots.Where(x=>x.LoyaltyAccountId==account.Id&&ids.Contains(x.Id)).ToListAsync(ct);
        if(lots.Count!=ids.Length)throw Conflict("Original points lots missing.");
        var left=count;var skip=prior;long expired=0;
        foreach(var use in source.LoyaltyLots)
        {
            var offset=Math.Min(skip,use.Points);skip-=offset;var take=Math.Min(left,use.Points-offset);
            if(take==0)continue;
            var lot=lots.Single(x=>x.Id==use.Id);
            if(lot.ExpiresAt.HasValue&&lot.ExpiresAt<=now)expired+=take;
            else
            {
                if(take>lot.OriginalPoints-lot.RemainingPoints||take>long.MaxValue-account.AvailablePoints)throw Conflict("Point lot restoration exceeds balance.");
                lot.RemainingPoints+=take;account.AvailablePoints+=take;
            }
            left-=take;if(left==0)break;
        }
        if(left!=0)throw Conflict("Point restoration did not reconcile.");
        account.UpdatedAt=now;
        db.LoyaltyTransactions.Add(new LoyaltyTransaction{LoyaltyAccountId=account.Id,Type="Refund",Points=count,ReferenceType="RewardRestoration",ReferenceId=order.Id,IdempotencyKey=key,CreatedAt=now,Description="Original order points restored"});
        if(expired>0)db.LoyaltyTransactions.Add(new LoyaltyTransaction{LoyaltyAccountId=account.Id,Type="Expire",Points=-expired,ReferenceType="Order",ReferenceId=order.Id,IdempotencyKey=key+":expired",CreatedAt=now,Description="Restored points have already expired"});
    }
}
