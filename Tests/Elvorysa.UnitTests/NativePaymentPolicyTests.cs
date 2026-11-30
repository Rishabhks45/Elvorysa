using Elvorysa.Contracts;
using Elvorysa.Mobile.Services;
using Xunit;

namespace Elvorysa.UnitTests;
public sealed class NativePaymentPolicyTests
{
    private static RazorpayCheckoutSession Session()=>new(Guid.NewGuid(),Guid.NewGuid(),PaymentGatewayMode.Test,"rzp_test_ABC123","order_ABC123",12345,"INR");
    [Fact]
    public void AcceptsOnlyMatchingTestSession()
    {
        var s=Session();
        Assert.True(NativePaymentPolicy.CanLaunch(s,s.OrderId,123.45m));
        Assert.False(NativePaymentPolicy.CanLaunch(s,s.OrderId,123.44m));
        Assert.False(NativePaymentPolicy.CanLaunch(s,Guid.NewGuid(),123.45m));
        Assert.False(NativePaymentPolicy.CanLaunch(s with {KeyId="rzp_live_ABC123"},s.OrderId,123.45m));
        Assert.False(NativePaymentPolicy.CanLaunch(s with {Mode=PaymentGatewayMode.Live},s.OrderId,123.45m));
        Assert.False(NativePaymentPolicy.CanLaunch(s with {Currency="USD"},s.OrderId,123.45m));
    }
    [Fact]
    public void RejectsMalformedOrMismatchedCallbacks()
    {
        var s=Session();var callback=new VerifyRazorpayPaymentRequest(s.GatewayOrderId,"pay_ABC123",new string('a',64));
        Assert.True(NativePaymentPolicy.ValidCallback(s,callback));
        Assert.False(NativePaymentPolicy.ValidCallback(s,callback with {RazorpayOrderId="order_other"}));
        Assert.False(NativePaymentPolicy.ValidCallback(s,callback with {RazorpaySignature="fake"}));
        Assert.False(NativePaymentPolicy.ValidCallback(s,callback with {RazorpayPaymentId=""}));
    }
}
