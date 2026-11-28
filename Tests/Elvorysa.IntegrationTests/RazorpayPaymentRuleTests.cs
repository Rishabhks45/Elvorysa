using Elvorysa.Application.Payments;
using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace Elvorysa.IntegrationTests;
public sealed class RazorpayPaymentRuleTests
{
    [Fact] public void AmountUsesExactPaise()
    {
        Assert.Equal(129955L,RazorpayPaymentRules.ToMinor(1299.55m));
        Assert.Throws<GatewayConfigurationException>(()=>RazorpayPaymentRules.ToMinor(1.001m));
        Assert.Throws<GatewayConfigurationException>(()=>RazorpayPaymentRules.ToMinor(0m));
    }
    [Fact] public void SignatureBindsStoredOrderAndPayment()
    {
        const string secret="test-only-secret";
        var sig=Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret),Encoding.UTF8.GetBytes("order_Test1|pay_Test1")));
        Assert.True(RazorpayPaymentRules.VerifyCheckout("order_Test1","pay_Test1",sig,secret));
        Assert.False(RazorpayPaymentRules.VerifyCheckout("order_Test2","pay_Test1",sig,secret));
        Assert.False(RazorpayPaymentRules.VerifyCheckout("order_Test1","pay_Test2",sig,secret));
    }
    [Fact] public void PaymentMustMatchAmountCurrencyOrderAndNotBeRefunded()
    {
        var p=new GatewayPayment("pay_Test1","order_Test1",10000,"INR","captured",true,0);
        RazorpayPaymentRules.ValidatePayment(p,p.Id,p.OrderId,10000);
        Assert.Throws<GatewayConfigurationException>(()=>RazorpayPaymentRules.ValidatePayment(p,p.Id,"order_Test2",10000));
        Assert.Throws<GatewayConfigurationException>(()=>RazorpayPaymentRules.ValidatePayment(p,p.Id,p.OrderId,10001));
        Assert.Throws<GatewayConfigurationException>(()=>RazorpayPaymentRules.ValidatePayment(p with{AmountRefunded=1},p.Id,p.OrderId,10000));
    }
}
