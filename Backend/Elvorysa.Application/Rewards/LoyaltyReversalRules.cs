using Elvorysa.Application.Payments;
namespace Elvorysa.Application.Rewards;
public static class LoyaltyReversalRules
{
    public static long Due(long awarded,decimal merchandise,decimal previousRefund,decimal currentRefund)
    {
        if(awarded<0||merchandise<=0||previousRefund<0||currentRefund<=0||previousRefund+currentRefund>merchandise)
            throw new GatewayConfigurationException("Loyalty refund allocation requires review.",409);
        long Cumulative(decimal amount)=>amount==merchandise?awarded:(long)decimal.Floor(awarded*(amount/merchandise));
        return Cumulative(previousRefund+currentRefund)-Cumulative(previousRefund);
    }
}
