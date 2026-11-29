using Elvorysa.Application.Payments;
namespace Elvorysa.Application.Rewards;
public sealed record LoyaltyLotBalance(Guid Id,long Remaining,DateTimeOffset CreatedAt,DateTimeOffset? ExpiresAt);
public sealed record LoyaltyLotUse(Guid Id,long Points);
public static class LoyaltyLotRules
{
    // Oldest earned/credited lot first; stable ID tie breaker.
    // Expired lots are never eligible, including at their exact expiry instant.
    public static LoyaltyLotUse[] Consume(IReadOnlyList<LoyaltyLotBalance> lots,long points,DateTimeOffset now)
    {
        if(points<=0||lots.Any(x=>x.Remaining<0)||lots.Select(x=>x.Id).Distinct().Count()!=lots.Count)
            throw new GatewayConfigurationException("Invalid loyalty lot deduction.",409);
        var remaining=points;var uses=new List<LoyaltyLotUse>();
        foreach(var lot in lots.Where(x=>x.Remaining>0&&(!x.ExpiresAt.HasValue||x.ExpiresAt>now)).OrderBy(x=>x.CreatedAt).ThenBy(x=>x.Id))
        {
            if(remaining==0)break;
            var take=Math.Min(remaining,lot.Remaining);uses.Add(new(lot.Id,take));remaining-=take;
        }
        if(remaining!=0)throw new GatewayConfigurationException("Insufficient unexpired loyalty points.",409);
        return uses.ToArray();
    }
}
