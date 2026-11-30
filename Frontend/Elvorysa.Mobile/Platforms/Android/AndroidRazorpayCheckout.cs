#if ELVORYSA_NATIVE_RAZORPAY_TEST
using Android.App;
using Android.Content;
using Elvorysa.Contracts;
using Microsoft.Maui.ApplicationModel;
namespace Elvorysa.Mobile.Services;

public sealed class AndroidRazorpayCheckout : INativeRazorpayCheckout
{
    private const int RequestCode=4821;
    private static readonly object Sync=new();
    private static Pending? current;
    private sealed record Pending(string Attempt,TaskCompletionSource<VerifyRazorpayPaymentRequest?> Completion);
    public bool IsAvailable=>Platform.CurrentActivity is not null;
    public async Task<VerifyRazorpayPaymentRequest?> OpenAsync(RazorpayCheckoutSession checkout,CancellationToken ct)
    {
        if(checkout.Mode!=PaymentGatewayMode.Test||!checkout.KeyId.StartsWith("rzp_test_",StringComparison.Ordinal))
            throw new InvalidOperationException("Only test payments are allowed.");
        ct.ThrowIfCancellationRequested();
        var pending=new Pending(Guid.NewGuid().ToString("N"),new(TaskCreationOptions.RunContinuationsAsynchronously));
        lock(Sync)
        {
            if(current is not null)throw new InvalidOperationException("Previous checkout is unresolved; check order status.");
            current=pending;
        }
        try
        {
            await MainThread.InvokeOnMainThreadAsync(()=>{
                var activity=Platform.CurrentActivity??throw new InvalidOperationException("Activity unavailable.");
                using var intent=new Intent();
                intent.SetClassName(activity,"com.elvorysa.bridge.CheckoutBridgeActivity");
                intent.PutExtra("attempt",pending.Attempt);
                intent.PutExtra("key",checkout.KeyId);
                intent.PutExtra("order",checkout.GatewayOrderId);
                intent.PutExtra("amount",checkout.AmountMinor);
                activity.StartActivityForResult(intent,RequestCode);
            });
        }
        catch
        {
            lock(Sync){if(ReferenceEquals(current,pending))current=null;}
            throw;
        }
        // A lost callback is not a declined payment. No automatic retry or
        // browser fallback, and a pending activity blocks another launch.
        return await pending.Completion.Task.WaitAsync(TimeSpan.FromMinutes(10),ct);
    }
    internal static void Receive(int requestCode,Result resultCode,Intent? data)
    {
        if(requestCode!=RequestCode)return;
        Pending? pending;
        lock(Sync)
        {
            pending=current;
            if(pending is null)return;
            if(data?.GetStringExtra("attempt") is { } attempt&&attempt!=pending.Attempt)return;
            current=null;
        }
        VerifyRazorpayPaymentRequest? callback=null;
        if(resultCode==Result.Ok&&data?.GetStringExtra("attempt")==pending.Attempt&&
            data.GetStringExtra("order") is { } order&&data.GetStringExtra("payment") is { } payment&&
            data.GetStringExtra("signature") is { } signature)
            callback=new(order,payment,signature);
        pending.Completion.TrySetResult(callback);
    }
}
#endif
