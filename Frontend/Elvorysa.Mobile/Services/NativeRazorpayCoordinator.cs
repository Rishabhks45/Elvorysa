using Elvorysa.Contracts;
using Elvorysa.Mobile.Authentication;

namespace Elvorysa.Mobile.Services;

// A platform binding must implement this interface using Razorpay's official
// Android/iOS Checkout SDK. No placeholder adapter is registered.
public interface INativeRazorpayCheckout
{
    bool IsAvailable { get; }
    Task<VerifyRazorpayPaymentRequest?> OpenAsync(RazorpayCheckoutSession checkout, CancellationToken ct);
}

public sealed class NativeRazorpayCoordinator(MobileRazorpayApi api, CheckoutApi orders,
    CustomerSession session, IEnumerable<INativeRazorpayCheckout> adapters)
{
    private readonly SemaphoreSlim gate = new(1, 1);
    public bool Available => adapters.Any(a => a.IsAvailable);

    // Never create a gateway order until a real adapter is present. No automatic
    // retries after launching payment: cancellation or lost callbacks are uncertain.
    public async Task<CheckoutOrderDto> PayAsync(SessionIdentity owner, Guid orderId, CancellationToken ct)
    {
        await gate.WaitAsync(ct);
        try
        {
            var adapter = adapters.FirstOrDefault(a => a.IsAvailable)
                ?? throw new InvalidOperationException("Native checkout is not available.");
            var order = await orders.Order(owner, orderId, ct);
            if (order.OrderStatus != "Confirmed" || order.PaymentStatus != "Pending" || order.CancellationRequestedAt.HasValue)
                return order;
            var availability = await orders.Availability(owner, ct);
            if (!availability.Enabled || availability.Mode != PaymentGatewayMode.Test)
                throw new InvalidOperationException("Native checkout is restricted to test mode.");
            var checkout = await api.CreateAsync(owner, orderId, ct);
            if (!NativePaymentPolicy.CanLaunch(checkout, orderId, order.Total))
                throw new InvalidOperationException("Invalid or non-test server checkout session. Check order status.");
            if (!ReferenceEquals(owner, session.Identity)) throw new UnauthorizedAccessException("Session changed.");
            var callback = await adapter.OpenAsync(checkout, ct);
            if (callback is not null)
            {
                if (!NativePaymentPolicy.ValidCallback(checkout, callback))
                    throw new InvalidOperationException("Invalid payment callback. Check order status.");
                await api.VerifyAsync(owner, orderId, callback, ct);
            }
            // A local success callback is never the final source of payment status.
            return await orders.Order(owner, orderId, ct);
        }
        finally { gate.Release(); }
    }
}
