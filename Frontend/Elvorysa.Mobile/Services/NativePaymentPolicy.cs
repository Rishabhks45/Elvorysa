using Elvorysa.Contracts;

namespace Elvorysa.Mobile.Services;

// Experimental platform adapters must not accept live gateway credentials.
public static class NativePaymentPolicy
{
    public static bool CanLaunch(RazorpayCheckoutSession session,Guid orderId,decimal expectedTotal)
    {
        return session.Mode==PaymentGatewayMode.Test&&session.OrderId==orderId&&orderId!=Guid.Empty&&
            session.PaymentId!=Guid.Empty&&session.Currency=="INR"&&session.AmountMinor>0&&
            expectedTotal>0&&expectedTotal<=long.MaxValue/100m&&expectedTotal*100m==session.AmountMinor&&
            Identifier(session.KeyId,"rzp_test_")&&Identifier(session.GatewayOrderId,"order_");
    }
    private static bool Identifier(string? value,string prefix)=>value is not null&&value.Length>prefix.Length&&value.Length<=128&&
        value.StartsWith(prefix,StringComparison.Ordinal)&&value[prefix.Length..].All(char.IsAsciiLetterOrDigit);
    public static bool ValidCallback(RazorpayCheckoutSession session,VerifyRazorpayPaymentRequest response)=>
        response.RazorpayOrderId==session.GatewayOrderId&&Identifier(response.RazorpayPaymentId,"pay_")&&
        response.RazorpaySignature is {Length:64} signature&&signature.All(char.IsAsciiHexDigit);
}
