#if ELVORYSA_NATIVE_RAZORPAY_IOS_TEST
using System.Runtime.InteropServices;
using System.Text.Json;
using Elvorysa.Contracts;
using Microsoft.Maui.ApplicationModel;

namespace Elvorysa.Mobile.Services;

public sealed class IosRazorpayCheckout : INativeRazorpayCheckout
{
    public bool IsAvailable=>OperatingSystem.IsIOS();
    private static readonly SemaphoreSlim Gate=new(1,1);
    private static bool unresolved;
    [DllImport("__Internal",EntryPoint="elvorysa_rzp_open_test")]
    private static extern int OpenTest([MarshalAs(UnmanagedType.LPUTF8Str)] string key,[MarshalAs(UnmanagedType.LPUTF8Str)] string order,long amount);
    [DllImport("__Internal",EntryPoint="elvorysa_rzp_take_result")]
    private static extern IntPtr TakeResult();
    [DllImport("__Internal",EntryPoint="elvorysa_rzp_free_result")]
    private static extern void FreeResult(IntPtr value);

    public async Task<VerifyRazorpayPaymentRequest?> OpenAsync(RazorpayCheckoutSession checkout,CancellationToken ct)
    {
        if(checkout.Mode!=PaymentGatewayMode.Test||!checkout.KeyId.StartsWith("rzp_test_",StringComparison.Ordinal))
            throw new InvalidOperationException("Only test payments are allowed.");
        await Gate.WaitAsync(ct);
        try
        {
            // If a previous callback was lost, discard its result only after it arrives.
            // The prior payment must be reconciled from the order screen.
            if(unresolved)
            {
                if(await MainThread.InvokeOnMainThreadAsync(ReadResult) is null)
                    throw new InvalidOperationException("Previous checkout is unresolved; check order status.");
                unresolved=false;
                throw new InvalidOperationException("Previous checkout completed; refresh order status before another attempt.");
            }
            ct.ThrowIfCancellationRequested();
            if(await MainThread.InvokeOnMainThreadAsync(()=>OpenTest(checkout.KeyId,checkout.GatewayOrderId,checkout.AmountMinor))!=1)
                throw new InvalidOperationException("Native test checkout could not open.");
            unresolved=true;
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromMinutes(10));
            while(true)
            {
                var json=await MainThread.InvokeOnMainThreadAsync(ReadResult);
                if(json is not null)
                {
                    unresolved=false;
                    using var result=JsonDocument.Parse(json);
                    var root=result.RootElement;
                    if(root.GetProperty("status").GetString()!="callback")return null;
                    return new(root.GetProperty("order").GetString()??"",root.GetProperty("payment").GetString()??"",root.GetProperty("signature").GetString()??"");
                }
                await Task.Delay(300,timeout.Token);
            }
        }
        finally{Gate.Release();}
    }
    private static string? ReadResult()
    {
        var value=TakeResult();
        if(value==IntPtr.Zero)return null;
        try{return Marshal.PtrToStringUTF8(value);}
        finally{FreeResult(value);}
    }
}
#endif
