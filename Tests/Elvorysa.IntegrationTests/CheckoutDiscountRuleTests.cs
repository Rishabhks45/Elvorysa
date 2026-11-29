using Elvorysa.Application.Payments;
using Xunit;
namespace Elvorysa.IntegrationTests;

public sealed class CheckoutDiscountRuleTests
{
    [Fact]
    public void PercentageAndMaximumDiscount()
    {
        Assert.Equal(75m,CheckoutDiscountRules.Discount("Percentage",10m,1000m,75m));
        Assert.Equal(100m,CheckoutDiscountRules.Discount("Fixed",150m,100m,null));
    }
    [Fact]
    public void AllocationsPreserveEveryPaise()
    {
        var values=CheckoutDiscountRules.Allocate([1m,1m,1m],0.01m);
        Assert.Equal(new[]{0.01m,0m,0m},values);
        var allocated=CheckoutDiscountRules.Allocate([100m,200m,300m],99.99m);
        Assert.Equal(99.99m,allocated.Sum());
        Assert.All(allocated,x=>Assert.Equal(x,decimal.Round(x,2)));
    }
    [Fact]
    public void DiscountDoesNotExceedLineValue()
    {
        var values=CheckoutDiscountRules.Allocate([0m,0.01m,100m],100.01m);
        Assert.Equal(new[]{0m,0.01m,100m},values);
    }
    [Fact]
    public void TaxIsCalculatedOnDiscountedBase()
    {
        var allocation=CheckoutDiscountRules.Allocate([100m,200m],30m);
        var tax=CheckoutDiscountRules.Round((100m-allocation[0])*18m/100m)+CheckoutDiscountRules.Round((200m-allocation[1])*5m/100m);
        Assert.Equal(25.20m,tax);
    }
    [Fact]
    public void PartialReturnsSumToOriginalPaidLine()
    {
        var first=CheckoutDiscountRules.RefundSlice(100m,3,0,1);
        var second=CheckoutDiscountRules.RefundSlice(100m,3,1,1);
        var third=CheckoutDiscountRules.RefundSlice(100m,3,2,1);
        Assert.Equal(33.33m,first);
        Assert.Equal(33.33m,second);
        Assert.Equal(33.34m,third);
        Assert.Equal(100m,first+second+third);
        Assert.Equal(33.34m,CheckoutDiscountRules.MaximumSlice(100m,3,1));
    }
    [Fact]
    public void RejectOverReturnAndOverDiscount()
    {
        Assert.Throws<GatewayConfigurationException>(()=>CheckoutDiscountRules.RefundSlice(100m,3,2,2));
        Assert.Throws<GatewayConfigurationException>(()=>CheckoutDiscountRules.Allocate([10m],11m));
    }
}
