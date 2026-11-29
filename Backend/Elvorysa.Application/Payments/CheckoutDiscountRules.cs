namespace Elvorysa.Application.Payments;

// Monetary amounts are expressed in INR. Discounts are allocated before tax.
// Largest remainder, stable input order, and integer paise prevent rounding drift.
public static class CheckoutDiscountRules
{
    public static decimal Round(decimal value)=>decimal.Round(value,2,MidpointRounding.AwayFromZero);
    public static decimal Discount(string type,decimal value,decimal subtotal,decimal? maximum)
    {
        if(subtotal<=0||value<=0||maximum is <=0||(type=="Percentage"&&value>100)||type is not ("Fixed" or "Percentage"))
            throw new GatewayConfigurationException("Invalid coupon configuration.",409);
        var requested=type=="Percentage"?subtotal*(value/100m):value;
        return Math.Min(subtotal,Math.Min(Round(requested),maximum??subtotal));
    }
    public static decimal[] Allocate(IReadOnlyList<decimal> amounts,decimal discount)
    {
        if(amounts.Count==0||amounts.Any(x=>x<0||Round(x)!=x)||discount<0||Round(discount)!=discount||discount>amounts.Sum())
            throw new GatewayConfigurationException("Invalid discount allocation.",409);
        var result=new decimal[amounts.Count];var total=amounts.Sum();
        if(discount==0)return result;
        var fractions=new decimal[amounts.Count];
        for(var i=0;i<amounts.Count;i++)
        {
            var exact=discount*(amounts[i]/total)*100m;
            var floor=decimal.Floor(exact);
            result[i]=floor/100m;fractions[i]=exact-floor;
        }
        var remaining=checked((int)((discount-result.Sum())*100m));
        foreach(var i in Enumerable.Range(0,amounts.Count).OrderByDescending(i=>fractions[i]).ThenBy(i=>i))
        {
            if(remaining==0)break;
            if(result[i]+0.01m<=amounts[i]){result[i]+=0.01m;remaining--;}
        }
        if(remaining!=0||result.Sum()!=discount)throw new GatewayConfigurationException("Discount rounding failed.",409);
        return result;
    }
    public static decimal RefundSlice(decimal total,int quantity,long previouslyInspected,int returned)
    {
        if(total<0||Round(total)!=total||quantity<=0||previouslyInspected<0||returned<=0||previouslyInspected+returned>quantity)
            throw new GatewayConfigurationException("Invalid return allocation.",409);
        // Adjacent cumulative slices telescope exactly to the original paid line amount.
        decimal Cumulative(long n)=>n==quantity?total:decimal.Floor(total*100m*n/quantity)/100m;
        return Cumulative(previouslyInspected+returned)-Cumulative(previouslyInspected);
    }
    public static decimal MaximumSlice(decimal total,int quantity,int returned)
        =>decimal.Ceiling(total*100m*returned/quantity)/100m;
}
