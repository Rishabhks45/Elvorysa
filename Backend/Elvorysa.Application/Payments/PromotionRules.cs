using Elvorysa.Contracts;
namespace Elvorysa.Application.Payments;

public static class PromotionRules
{
    // Buy X Get Y is same-SKU only. All purchased units remain on the
    // original paid line, with its discount spread over the entire quantity.
    public static decimal[]? Calculate(IReadOnlyList<CheckoutQuoteLine> lines,IReadOnlyList<bool> eligible,
        string type,decimal value,decimal minimum,decimal? cap,int minQuantity,int? buy,int? get)
    {
        if(lines.Count!=eligible.Count||minQuantity<1)return null;
        var amounts=lines.Select((x,i)=>eligible[i]?x.UnitPrice*x.Quantity:0m).ToArray();
        var subtotal=amounts.Sum();
        if(subtotal<=0||subtotal<minimum||lines.Where((x,i)=>eligible[i]).Sum(x=>x.Quantity)<minQuantity)return null;
        decimal[] allocations;
        if(buy.HasValue||get.HasValue)
        {
            if(buy is not (>=1 and <=19)||get is not (>=1 and <=19)||buy+get>20||type!="Percentage"||value!=100)return null;
            var rewards=lines.Select((x,i)=>eligible[i]?x.UnitPrice*(x.Quantity/(buy.Value+get.Value))*get.Value:0m).ToArray();
            var reward=rewards.Sum();
            if(reward<=0)return null;
            allocations=CheckoutDiscountRules.Allocate(rewards,Math.Min(reward,cap??reward));
        }
        else
        {
            allocations=CheckoutDiscountRules.Allocate(amounts,CheckoutDiscountRules.Discount(type,value,subtotal,cap));
        }
        if(allocations.Sum()<=0)return null;
        for(int i=0;i<lines.Count;i++)
        {
            var line=lines[i];var net=line.UnitPrice*line.Quantity-allocations[i];
            if(net<0||net+CheckoutDiscountRules.Round(net*line.TaxRate/100m)<0.01m*line.Quantity)return null;
        }
        return allocations;
    }
}
