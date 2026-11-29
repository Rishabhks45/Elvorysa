using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
namespace Elvorysa.Application.Finance;

public static class GstCreditAllocationRules
{
    // Preserve the original invoiced GST component ceilings. Adjust only
    // small rounding differences caused by independently allocated tenders.
    // Larger differences or inconsistent historical records require review.
    public static GstInvoiceLine Allocate(GstInvoiceLine original,IReadOnlyList<GstInvoiceLine> earlier,int quantity,decimal refund)
    {
        var used=earlier.Sum(x=>(long)x.Quantity);
        if(quantity<=0||used<0||used+quantity>original.Quantity||refund<=0||decimal.Round(refund,2)!=refund)
            throw Error();
        decimal[] originalParts=[original.Taxable,original.Cgst,original.Sgst,original.Igst];
        decimal[] previous=[earlier.Sum(x=>x.Taxable),earlier.Sum(x=>x.Cgst),earlier.Sum(x=>x.Sgst),earlier.Sum(x=>x.Igst)];
        var remaining=originalParts.Select((v,i)=>v-previous[i]).ToArray();
        if(remaining.Any(v=>v<0)||refund>remaining.Sum()||
            used+quantity==original.Quantity&&refund!=remaining.Sum())throw Error();
        var allocated=originalParts.Select((v,i)=>Math.Min(remaining[i],CheckoutDiscountRules.RefundSlice(v,original.Quantity,used,quantity))).ToArray();
        var minimumTaxable=Math.Max(0,remaining[0]-original.UnitPrice*(original.Quantity-used-quantity));
        var maximumTaxable=Math.Min(remaining[0],original.UnitPrice*quantity);
        if(minimumTaxable>maximumTaxable)throw Error();
        allocated[0]=Math.Clamp(allocated[0],minimumTaxable,maximumTaxable);
        var delta=refund-allocated.Sum();
        // Up to four paise of difference for independent monetary component
        // rounding. Do not silently reclassify larger price/tax differences.
        if(Math.Abs(delta)>0.04m)throw Error();
        while(delta!=0)
        {
            var changed=false;
            for(int i=0;i<allocated.Length&&delta!=0;i++)
            {
                var cap=i==0?Math.Min(remaining[0],original.UnitPrice*quantity):remaining[i];
                if(delta>0&&allocated[i]+0.01m<=cap){allocated[i]+=0.01m;delta-=0.01m;changed=true;}
                else if(delta<0&&allocated[i]-0.01m>=(i==0?minimumTaxable:0m)){allocated[i]-=0.01m;delta+=0.01m;changed=true;}
            }
            if(!changed)throw Error();
        }
        return original with{Quantity=quantity,Taxable=allocated[0],Discount=original.UnitPrice*quantity-allocated[0],
            Cgst=allocated[1],Sgst=allocated[2],Igst=allocated[3],Total=refund};
    }
    private static GatewayConfigurationException Error()=>new("Partial refund tax rounding requires manual reconciliation.",409);
}
