using Elvorysa.Application.Payments;

namespace Elvorysa.Application.Rewards;
public sealed record RewardTender(decimal Gateway,decimal Wallet,decimal Loyalty,decimal GiftCard)
{
    public decimal Total=>Gateway+Wallet+Loyalty+GiftCard;
    public decimal[] Amounts()=>[Gateway,Wallet,Loyalty,GiftCard];
    public static RewardTender From(decimal[] a)=>new(a[0],a[1],a[2],a[3]);
}
public sealed record TenderAllocationLine(Guid? OrderItemId,decimal Payable,RewardTender Tender,RewardTender[]? Units=null);
public sealed record TenderAllocationSnapshot(int Version,TenderAllocationLine[] Lines,Guid? WalletId=null,Guid? GiftCardId=null,string? Mode=null,Guid? LoyaltyAccountId=null,decimal? LoyaltyRate=null,LoyaltyLotUse[]? LoyaltyLots=null);
public static class RewardAllocationRules
{
    private static bool Valid(decimal value)=>value>=0&&value<=9999999999999999.99m&&decimal.Round(value,2)==value;
    // Each line's paid amount is frozen, including tax. Delivery can be a separate
    // non-returnable row. Allocate tenders in fixed order using remaining row capacities.
    public static RewardTender[] Allocate(IReadOnlyList<decimal> payableRows,RewardTender tender)
    {
        if(payableRows.Count==0||payableRows.Any(v=>!Valid(v))||tender.Amounts().Any(v=>!Valid(v))||payableRows.Sum()!=tender.Total)
            throw new GatewayConfigurationException("Tender amounts do not reconcile.",409);
        var remaining=payableRows.ToArray();
        var amounts=tender.Amounts();var cols=new decimal[4][];
        for(int k=0;k<4;k++)
        {
            cols[k]=CheckoutDiscountRules.Allocate(remaining,amounts[k]);
            for(int i=0;i<remaining.Length;i++)remaining[i]-=cols[k][i];
        }
        if(remaining.Any(x=>x!=0))throw new GatewayConfigurationException("Tender allocation failed.",409);
        return Enumerable.Range(0,payableRows.Count).Select(i=>new RewardTender(cols[0][i],cols[1][i],cols[2][i],cols[3][i])).ToArray();
    }
    // Preserve at least one gateway paise per purchased unit, so every valid
    // partial merchandise return has a positive provider refund.
    public static RewardTender[] AllocateMixed(IReadOnlyList<decimal> rows,IReadOnlyList<int> quantities,RewardTender tender)
    {
        if(rows.Count!=quantities.Count||quantities.Any(q=>q<0)||rows.Where((v,i)=>v<quantities[i]*0.01m).Any())
            throw new GatewayConfigurationException("Unsupported mixed tender line.",409);
        var minimum=quantities.Sum(q=>q*0.01m);
        if(tender.Gateway<minimum)throw new GatewayConfigurationException("Leave a sufficient online payment amount.",409);
        var result=Allocate(rows.Select((v,i)=>v-quantities[i]*0.01m).ToArray(),tender with {Gateway=tender.Gateway-minimum});
        return result.Select((v,i)=>v with {Gateway=v.Gateway+quantities[i]*0.01m}).ToArray();
    }
    public static RewardTender Slice(RewardTender original,int quantity,long previous,int returned)
        =>RewardTender.From(original.Amounts().Select(v=>CheckoutDiscountRules.RefundSlice(v,quantity,previous,returned)).ToArray());
    public static RewardTender Sum(IEnumerable<RewardTender> values)
    {
        var a=values.ToArray();
        return new(a.Sum(x=>x.Gateway),a.Sum(x=>x.Wallet),a.Sum(x=>x.Loyalty),a.Sum(x=>x.GiftCard));
    }
    // Allocate indivisible points to individual units BEFORE assigning money tenders.
    // Each unit keeps its exact gross value and at least one gateway paise.
    // Shipping may receive money credits, but never points.
    public static RewardTender[][] AllocateInternal(IReadOnlyList<decimal> rows,IReadOnlyList<int> quantities,RewardTender tender)
    {
        if(rows.Count!=quantities.Count||rows.Count==0||quantities.Any(q=>q<0||q>20)||
            tender.Gateway!=0||tender.Loyalty!=0||tender.Total<=0||tender.Total!=rows.Sum())
            throw new GatewayConfigurationException("Invalid full-credit allocation.",409);
        var units=new List<(int Row,decimal Value)>();
        for(var i=0;i<rows.Count;i++)
        {
            if(quantities[i]==0)units.Add((i,rows[i]));
            else for(var j=0;j<quantities[i];j++)
            {
                var value=CheckoutDiscountRules.RefundSlice(rows[i],quantities[i],j,1);
                if(value<=0)throw new GatewayConfigurationException("Zero-value return unit requires review.",409);
                units.Add((i,value));
            }
        }
        var split=Allocate(units.Select(x=>x.Value).ToArray(),tender);
        return Enumerable.Range(0,rows.Count).Select(row=>units.Select((u,i)=>(u,i)).Where(x=>x.u.Row==row).Select(x=>split[x.i]).ToArray()).ToArray();
    }
    public static RewardTender[][] AllocatePoints(IReadOnlyList<decimal> rows,IReadOnlyList<int> quantities,RewardTender tender,long points,decimal rate)
    {
        if(rows.Count!=quantities.Count||rows.Count==0||quantities.Any(q=>q<0||q>20)||
            points<=0||RedemptionValue(points,rate)!=tender.Loyalty||tender.Total!=rows.Sum())
            throw new GatewayConfigurationException("Invalid point allocation.",409);
        var units=new List<(int Row,decimal Value,bool Merchandise)>();
        for(var i=0;i<rows.Count;i++)
        {
            if(quantities[i]==0)units.Add((i,rows[i],false));
            else for(var j=0;j<quantities[i];j++)units.Add((i,CheckoutDiscountRules.RefundSlice(rows[i],quantities[i],j,1),true));
        }
        var pointAmounts=new decimal[units.Count];var left=points;
        foreach(var i in Enumerable.Range(0,units.Count).Where(i=>units[i].Merchandise).OrderByDescending(i=>units[i].Value).ThenBy(i=>i))
        {
            var capacity=Math.Max(0,decimal.Floor((units[i].Value-0.01m)/rate));
            var take=(long)Math.Min(left,capacity);
            pointAmounts[i]=take*rate;left-=take;if(left==0)break;
        }
        if(left!=0)throw new GatewayConfigurationException("Points exceed eligible merchandise capacity.",409);
        var remaining=units.Select((u,i)=>u.Value-pointAmounts[i]).ToArray();
        var money=AllocateMixed(remaining,units.Select(u=>u.Merchandise?1:0).ToArray(),tender with{Loyalty=0});
        return Enumerable.Range(0,rows.Count).Select(row=>units.Select((u,i)=>(u,i)).Where(x=>x.u.Row==row)
            .Select(x=>money[x.i] with{Loyalty=pointAmounts[x.i]}).ToArray()).ToArray();
    }
    public static RewardTender Slice(TenderAllocationLine line,int quantity,long previous,int returned)
    {
        if(line.Units is null)return Slice(line.Tender,quantity,previous,returned);
        if(line.Units.Length!=quantity||previous<0||returned<=0||previous+returned>quantity)
            throw new GatewayConfigurationException("Invalid unit tender snapshot.",409);
        return Sum(line.Units.Skip((int)previous).Take(returned));
    }
    // Persist this result before any provider operation. Reuse the saved split on retries.
    // Already-refunded includes reserved/in-flight refunds to prevent double allocation.
    public static RewardTender Refund(RewardTender original,RewardTender alreadyRefunded,decimal requested)
    {
        var paid=original.Amounts();var used=alreadyRefunded.Amounts();
        if(paid.Any(v=>!Valid(v))||used.Any(v=>!Valid(v))||!Valid(requested)||requested==0)
            throw new GatewayConfigurationException("Invalid refund allocation.",409);
        var remaining=paid.Select((v,i)=>v-used[i]).ToArray();
        if(remaining.Any(v=>v<0)||requested>remaining.Sum())
            throw new GatewayConfigurationException("Refund exceeds remaining tender amounts.",409);
        return RewardTender.From(CheckoutDiscountRules.Allocate(remaining,requested));
    }
    // Rate and expiry policy must be set by the business. No default award rate.
    public static long Earn(decimal eligibleNetSpend,decimal pointsPerRupee)
    {
        if(!Valid(eligibleNetSpend)||pointsPerRupee<0||pointsPerRupee>100)
            throw new GatewayConfigurationException("Invalid loyalty earning policy.",409);
        var points=decimal.Floor(eligibleNetSpend*pointsPerRupee);
        if(points>long.MaxValue)throw new GatewayConfigurationException("Loyalty earning exceeds supported range.",409);
        return (long)points;
    }
    public static decimal RedemptionValue(long points,decimal rupeesPerPoint)
    {
        if(points<0||rupeesPerPoint<=0||!Valid(rupeesPerPoint))
            throw new GatewayConfigurationException("Invalid loyalty redemption policy.",409);
        var amount=points*rupeesPerPoint;
        if(!Valid(amount))throw new GatewayConfigurationException("Loyalty redemption exceeds supported range.",409);
        return amount;
    }
}
