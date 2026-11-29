using Elvorysa.Application.Rewards;
using Elvorysa.Application.Payments;
using Xunit;

namespace Elvorysa.IntegrationTests;
public sealed class RewardAllocationRuleTests
{
    [Fact]
    public void AllTenderColumnsAndLineTotalsReconcile()
    {
        var rows=new[]{118.01m,72.03m,10m};
        var tender=new RewardTender(100m,50m,20m,30.04m);
        var allocation=RewardAllocationRules.Allocate(rows,tender);
        Assert.Equal(rows,allocation.Select(x=>x.Total).ToArray());
        Assert.Equal(tender.Gateway,allocation.Sum(x=>x.Gateway));
        Assert.Equal(tender.Wallet,allocation.Sum(x=>x.Wallet));
        Assert.Equal(tender.Loyalty,allocation.Sum(x=>x.Loyalty));
        Assert.Equal(tender.GiftCard,allocation.Sum(x=>x.GiftCard));
    }
    [Fact]
    public void GatewayOnlyAndZeroShippingPreserveOriginalValues()
    {
        Assert.Equal(new[]{new RewardTender(10.01m,0,0,0),new RewardTender(0,0,0,0)},RewardAllocationRules.Allocate([10.01m,0],new(10.01m,0,0,0)));
    }
    [Fact]
    public void PartialRefundsPreserveEveryPaiseAndNeverOverdrawTender()
    {
        var original=new RewardTender(1.01m,2.02m,3.03m,4.04m);
        var first=RewardAllocationRules.Refund(original,new(0,0,0,0),3.33m);
        var second=RewardAllocationRules.Refund(original,first,6.77m);
        Assert.Equal(3.33m,first.Total);
        Assert.Equal(6.77m,second.Total);
        Assert.Equal(original.Gateway,first.Gateway+second.Gateway);
        Assert.Equal(original.Wallet,first.Wallet+second.Wallet);
        Assert.Equal(original.Loyalty,first.Loyalty+second.Loyalty);
        Assert.Equal(original.GiftCard,first.GiftCard+second.GiftCard);
        Assert.Throws<GatewayConfigurationException>(()=>RewardAllocationRules.Refund(original,first,6.78m));
    }
    [Fact]
    public void RejectInvalidOrUnbalancedTender()
    {
        Assert.Throws<GatewayConfigurationException>(()=>RewardAllocationRules.Allocate([10m],new(9m,0,0,0)));
        Assert.Throws<GatewayConfigurationException>(()=>RewardAllocationRules.Allocate([10m],new(11m,-1m,0,0)));
        Assert.Throws<GatewayConfigurationException>(()=>RewardAllocationRules.Refund(new(5m,5m,0,0),new(6m,0,0,0),1m));
    }
    [Fact]
    public void ExplicitLoyaltyRatesAndIntegerPoints()
    {
        Assert.Equal(9L,RewardAllocationRules.Earn(99m,0.1m));
        Assert.Equal(12.50m,RewardAllocationRules.RedemptionValue(50,0.25m));
        Assert.Throws<GatewayConfigurationException>(()=>RewardAllocationRules.RedemptionValue(-1,1m));
    }
    [Fact]
    public void GiftCodeIsHighEntropyAndOnlyDigestIsStored()
    {
        var code=GiftCodeRules.Generate();var hash=GiftCodeRules.Hash(code);
        Assert.Equal(64,code.Length);Assert.Equal(64,hash.Length);
        Assert.NotEqual(code,hash);Assert.NotEqual(code,GiftCodeRules.Generate());
        Assert.Equal(hash,GiftCodeRules.Hash(code.ToLowerInvariant()));
        Assert.Throws<ArgumentException>(()=>GiftCodeRules.Hash("1234"));
    }
    [Fact]
    public void AdministrativeCreditFlagsDefaultOff()
    {
        var options=new RewardsEngineOptions();
        Assert.False(options.WalletAdjustmentsEnabled);
        Assert.False(options.GiftCardIssuanceEnabled);
    }
}
