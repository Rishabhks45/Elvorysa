using Elvorysa.Application.Payments;
using Elvorysa.Application.Rewards;
using Xunit;

namespace Elvorysa.IntegrationTests;

public sealed class RewardLifecycleRuleTests
{
    [Fact]
    public void MixedAllocationReservesGatewayPaisePerUnit()
    {
        var rows=new[]{100m,200m,10m};
        var amounts=RewardAllocationRules.AllocateMixed(rows,[3,2,0],new(100m,80m,0,130m));
        Assert.Equal(rows,amounts.Select(x=>x.Total).ToArray());
        Assert.Equal(100m,amounts.Sum(x=>x.Gateway));
        Assert.Equal(80m,amounts.Sum(x=>x.Wallet));
        Assert.Equal(130m,amounts.Sum(x=>x.GiftCard));
        Assert.True(amounts[0].Gateway>=0.03m);
        Assert.True(amounts[1].Gateway>=0.02m);
    }
    [Fact]
    public void PartialReturnsReconcileEveryOriginalTender()
    {
        var original=new RewardTender(0.03m,3.01m,0,1.01m);
        var first=RewardAllocationRules.Slice(original,3,0,1);
        var second=RewardAllocationRules.Slice(original,3,1,1);
        var third=RewardAllocationRules.Slice(original,3,2,1);
        Assert.All(new[]{first,second,third},x=>Assert.True(x.Gateway>=0.01m));
        for(var i=0;i<4;i++)
            Assert.Equal(original.Amounts()[i],first.Amounts()[i]+second.Amounts()[i]+third.Amounts()[i]);
    }
    [Fact]
    public void InsufficientGatewayShareIsRejected()
    {
        Assert.Throws<GatewayConfigurationException>(()=>RewardAllocationRules.AllocateMixed([100m],[20],new(0.19m,99.81m,0,0)));
    }
    [Fact]
    public void FifoDeductionSkipsExpiredLots()
    {
        var now=new DateTimeOffset(2026,11,29,0,0,0,TimeSpan.Zero);
        var expired=new LoyaltyLotBalance(Guid.NewGuid(),100,now.AddDays(-20),now);
        var old=new LoyaltyLotBalance(Guid.NewGuid(),30,now.AddDays(-10),null);
        var newer=new LoyaltyLotBalance(Guid.NewGuid(),50,now.AddDays(-5),now.AddDays(10));
        Assert.Equal(new[]{new LoyaltyLotUse(old.Id,30),new LoyaltyLotUse(newer.Id,10)},LoyaltyLotRules.Consume([newer,expired,old],40,now));
        Assert.Throws<GatewayConfigurationException>(()=>LoyaltyLotRules.Consume([expired,old,newer],81,now));
    }
    [Fact]
    public void MixedRedemptionDefaultsOff()
    {
        var options=new RazorpayCheckoutOptions();
        Assert.False(options.WalletRedemptionEnabled);
        Assert.False(options.GiftCardRedemptionEnabled);
        Assert.Null(new RewardsEngineOptions().LoyaltyAdjustmentExpiryDays);
    }
}
