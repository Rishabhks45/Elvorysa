using Elvorysa.Application.Payments;
using Elvorysa.Application.Rewards;
using Elvorysa.Contracts;
using Elvorysa.Domain.Identity;
using Elvorysa.Domain.Orders;
using Elvorysa.Domain.Rewards;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace Elvorysa.Persistence.Rewards;

// Called inside the fulfillment/refund transaction under StockWriteLock.
// No retroactive awards, no test-mode credits, no awards on reward-funded orders.
public static class LoyaltyEarning
{
    public static async Task EarnDelivered(ElvorysaDbContext db,Order order,RewardsEngineOptions? policy,TimeProvider clock,CancellationToken ct)
    {
        if(policy?.AutomaticEarningEnabled!=true||!order.UserId.HasValue||RewardLifecycle.Mixed(order)||order.PaymentStatus!="Paid")return;
        if(policy.PointsPerRupee is not (>0 and <=100)||policy.EarnedPointsExpiryDays is not (>=1 and <=1825))
            throw new GatewayConfigurationException("Configure approved loyalty earning rate and expiry before enabling.",409);
        var mode="{\"Mode\":"+(int)PaymentGatewayMode.Live+"}";
        var live=await db.Payments.FromSqlInterpolated($"""
            SELECT p.* FROM payments p WHERE p.gateway='Razorpay'
            AND EXISTS (SELECT 1 FROM payment_transactions t WHERE t.payment_id=p.id AND t.type='RazorpayCreateIntent'
                AND t.response_json @> CAST({mode} AS jsonb))
            """).AsNoTracking().AnyAsync(p=>p.OrderId==order.Id&&p.Status=="Paid"&&p.PaidAt!=null&&p.Amount==order.GrandTotal,ct);
        if(!live)return;
        var key="earn:order:"+order.Id.ToString("N");
        if(await db.LoyaltyTransactions.AnyAsync(x=>x.IdempotencyKey==key,ct))return;
        var points=RewardAllocationRules.Earn(order.Subtotal-order.Discount,policy.PointsPerRupee.Value);
        if(points==0)return;
        var now=clock.GetUtcNow();
        var account=await db.LoyaltyAccounts.SingleOrDefaultAsync(x=>x.UserId==order.UserId,ct);
        if(account is null){account=new LoyaltyAccount{UserId=order.UserId.Value,CreatedAt=now};db.LoyaltyAccounts.Add(account);}
        await new LoyaltyLots(db,clock).Load(account,now,ct);
        if(account.AvailablePoints>long.MaxValue-points||account.LifetimePoints>long.MaxValue-points)
            throw new GatewayConfigurationException("Loyalty balance limit reached.",409);
        var earn=new LoyaltyTransaction{LoyaltyAccountId=account.Id,Type="Earn",Points=points,ReferenceType="Order",ReferenceId=order.Id,IdempotencyKey=key,ExpiresAt=now.AddDays(policy.EarnedPointsExpiryDays.Value),CreatedAt=now,Description="Delivered order reward"};
        db.LoyaltyTransactions.Add(earn);
        db.LoyaltyPointLots.Add(new LoyaltyPointLot{LoyaltyAccountId=account.Id,SourceTransactionId=earn.Id,OriginalPoints=points,RemainingPoints=points,CreatedAt=now,ExpiresAt=earn.ExpiresAt});
        account.AvailablePoints+=points;account.LifetimePoints+=points;account.UpdatedAt=now;
    }

    public static async Task ReverseRefund(ElvorysaDbContext db,Order order,Guid refundId,decimal refundAmount,TimeProvider clock,CancellationToken ct)
    {
        var earn=await db.LoyaltyTransactions.AsNoTracking().SingleOrDefaultAsync(x=>x.IdempotencyKey=="earn:order:"+order.Id.ToString("N"),ct);
        if(earn is null)return;
        // Reversal uses the original award, not today's earning rate. Since earning
        // is gateway-only, refund.Amount is the actual merchandise refund.
        var merchandise=await db.OrderItems.Where(x=>x.OrderId==order.Id).SumAsync(x=>x.Total,ct);
        var before=await (from r in db.Refunds.AsNoTracking() join p in db.Payments.AsNoTracking() on r.PaymentId equals (Guid?)p.Id
            where p.OrderId==order.Id&&r.Id!=refundId&&r.Status=="Succeeded" select r.Amount).SumAsync(ct);
        var requested=LoyaltyReversalRules.Due(earn.Points,merchandise,before,refundAmount);
        if(requested==0)return;
        var key="earn-reverse:"+refundId.ToString("N");
        if(await db.LoyaltyTransactions.AnyAsync(x=>x.IdempotencyKey==key,ct))return;
        var account=await db.LoyaltyAccounts.SingleAsync(x=>x.Id==earn.LoyaltyAccountId&&x.UserId==order.UserId,ct);
        var now=clock.GetUtcNow();
        var lots=await new LoyaltyLots(db,clock).Load(account,now,ct);
        var lot=lots.SingleOrDefault(x=>x.SourceTransactionId==earn.Id)??throw new GatewayConfigurationException("Original earning lot missing.",409);
        // No debt or unrelated point clawback. The explicit business policy is
        // to reverse available points from the original award only; log shortfalls.
        var actual=Math.Min(requested,lot.RemainingPoints);
        if(actual>0)
        {
            lot.RemainingPoints-=actual;account.AvailablePoints-=actual;account.UpdatedAt=now;
            db.LoyaltyTransactions.Add(new LoyaltyTransaction{LoyaltyAccountId=account.Id,Type="Refund",Points=-actual,ReferenceType="Order",ReferenceId=order.Id,IdempotencyKey=key,CreatedAt=now,Description="Returned order earning reversal"});
        }
        if(actual<requested)db.UserActivityLogs.Add(new UserActivityLog{EntityName="LoyaltyAccount",EntityId=account.Id,Action="LoyaltyReversalShortfall",CreatedAt=now,NewValues=JsonSerializer.Serialize(new{OrderId=order.Id,RefundId=refundId,Requested=requested,Reversed=actual})});
    }
}
