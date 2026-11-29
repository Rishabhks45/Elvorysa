using Elvorysa.Application.Rewards;
using Xunit;
namespace Elvorysa.IntegrationTests;
public sealed class LoyaltyEarningRulesTests
{
    [Fact]
    public void RefundReversalsConserveOriginalIntegerPoints()
    {
        Assert.Equal(3L,LoyaltyReversalRules.Due(10,100m,0,33.33m));
        Assert.Equal(3L,LoyaltyReversalRules.Due(10,100m,33.33m,33.33m));
        Assert.Equal(4L,LoyaltyReversalRules.Due(10,100m,66.66m,33.34m));
    }
    [Fact]
    public void EarningRequiresExplicitPolicy()
    {
        var policy=new RewardsEngineOptions();
        Assert.False(policy.AutomaticEarningEnabled);
        Assert.Null(policy.PointsPerRupee);
        Assert.Null(policy.EarnedPointsExpiryDays);
    }
}
