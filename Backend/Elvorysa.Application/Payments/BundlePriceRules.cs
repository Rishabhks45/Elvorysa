using Elvorysa.Contracts;
namespace Elvorysa.Application.Payments;

public static class BundlePriceRules
{
    public static decimal[] Allocate(IReadOnlyList<CheckoutQuoteLine> lines,BundleCheckoutSnapshot bundle)
    {
        var subtotal=lines.Sum(x=>x.UnitPrice*x.Quantity);
        var price=bundle.UnitPrice*bundle.Quantity;
        if(bundle.Quantity is <1 or >20||bundle.UnitPrice<=0||price>subtotal||CheckoutDiscountRules.Round(price)!=price||
            bundle.Components.Length!=lines.Count||bundle.Components.Select(x=>x.VariantId).Distinct().Count()!=lines.Count||
            !bundle.Components.All(c=>c.Quantity>0&&lines.Any(l=>l.VariantId==c.VariantId&&l.Quantity==(long)c.Quantity*bundle.Quantity)))
            throw new GatewayConfigurationException("Bundle composition or price changed; review the offer.",409);
        var allocated=CheckoutDiscountRules.Allocate(lines.Select(l=>l.UnitPrice*l.Quantity).ToArray(),subtotal-price);
        if(lines.Where((l,i)=>l.UnitPrice*l.Quantity-allocated[i]<0.01m*l.Quantity).Any())
            throw new GatewayConfigurationException("Bundle price is too low for component return allocation.",409);
        return allocated;
    }
    public static bool Matches(BundleCheckoutSnapshot bundle,IReadOnlyList<CheckoutQuoteLine> lines,decimal subtotal,decimal discount,decimal tax,decimal shipping,decimal total)
    {
        try
        {
            var expected=Allocate(lines,bundle);
            return lines.Sum(l=>l.UnitPrice*l.Quantity)==subtotal&&lines.Sum(l=>l.Discount)==discount&&
                lines.Sum(l=>l.TaxAmount)==tax&&lines.Sum(l=>l.Total)+shipping==total&&
                lines.Select((l,i)=>l.Discount==expected[i]&&
                    l.TaxAmount==CheckoutDiscountRules.Round((l.UnitPrice*l.Quantity-l.Discount)*l.TaxRate/100m)&&
                    l.Total==l.UnitPrice*l.Quantity-l.Discount+l.TaxAmount).All(x=>x);
        }
        catch(GatewayConfigurationException){return false;}
    }
}
