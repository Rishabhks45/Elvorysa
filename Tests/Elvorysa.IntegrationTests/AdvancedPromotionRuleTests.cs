using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using Xunit;

namespace Elvorysa.IntegrationTests;

public sealed class AdvancedPromotionRuleTests
{
    private static CheckoutQuoteLine Line(Guid id,int quantity,decimal unit,decimal rate=18m)
    {
        var tax=CheckoutDiscountRules.Round(quantity*unit*rate/100m);
        return new(id,"Product","SKU",quantity,unit,rate,tax,quantity*unit+tax);
    }
    [Fact]
    public void ScopedDiscountDoesNotTouchOtherProducts()
    {
        var rows=new[]{Line(Guid.NewGuid(),2,100m),Line(Guid.NewGuid(),1,200m)};
        Assert.Equal(new[]{20m,0m},PromotionRules.Calculate(rows,[true,false],"Percentage",10m,100m,null,2,null,null));
        Assert.Null(PromotionRules.Calculate(rows,[true,false],"Fixed",20m,201m,null,1,null,null));
        Assert.Null(PromotionRules.Calculate(rows,[true,false],"Fixed",20m,0m,null,3,null,null));
    }
    [Fact]
    public void BuyTwoGetOneAppliesOnlyCompleteSameSkuGroups()
    {
        var rows=new[]{Line(Guid.NewGuid(),7,100m),Line(Guid.NewGuid(),2,200m)};
        Assert.Equal(new[]{200m,0m},PromotionRules.Calculate(rows,[true,true],"Percentage",100m,0m,null,1,2,1));
        Assert.Null(PromotionRules.Calculate([Line(Guid.NewGuid(),2,100m),Line(Guid.NewGuid(),1,100m)],[true,true],"Percentage",100m,0m,null,1,2,1));
    }
    [Fact]
    public void BuyGetCapAndZeroValueProtection()
    {
        var rows=new[]{Line(Guid.NewGuid(),3,100m)};
        Assert.Equal(new[]{50m},PromotionRules.Calculate(rows,[true],"Percentage",100m,0m,50m,1,2,1));
        Assert.Null(PromotionRules.Calculate(rows,[true],"Percentage",100m,0m,null,1,null,null));
    }
    [Fact]
    public void BundleAllocatesPriceAndTaxToRealComponents()
    {
        var a=Guid.NewGuid();var b=Guid.NewGuid();
        var rows=new[]{Line(a,2,100m),Line(b,1,200m,5m)};
        var bundle=new BundleCheckoutSnapshot(Guid.NewGuid(),"Set",1,300m,[new(a,2),new(b,1)]);
        var allocated=BundlePriceRules.Allocate(rows,bundle);
        Assert.Equal(new[]{50m,50m},allocated);
        var final=rows.Select((l,i)=>{
            var net=l.UnitPrice*l.Quantity-allocated[i];var tax=CheckoutDiscountRules.Round(net*l.TaxRate/100m);
            return l with {Discount=allocated[i],TaxAmount=tax,Total=net+tax};
        }).ToArray();
        Assert.True(BundlePriceRules.Matches(bundle,final,400m,100m,34.5m,0m,334.5m));
        Assert.False(BundlePriceRules.Matches(bundle,final,400m,99m,34.5m,0m,334.5m));
        Assert.Equal(final[0].Total,CheckoutDiscountRules.RefundSlice(final[0].Total,2,0,1)+CheckoutDiscountRules.RefundSlice(final[0].Total,2,1,1));
    }
    [Fact]
    public void BundleRejectsWrongComponentQuantityAndOverpricing()
    {
        var a=Guid.NewGuid();var rows=new[]{Line(a,2,100m)};
        Assert.Throws<GatewayConfigurationException>(()=>BundlePriceRules.Allocate(rows,new(Guid.NewGuid(),"Set",1,201m,[new(a,2)])));
        Assert.Throws<GatewayConfigurationException>(()=>BundlePriceRules.Allocate(rows,new(Guid.NewGuid(),"Set",1,100m,[new(a,1)])));
    }
}
