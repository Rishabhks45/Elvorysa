using System.Text;
using Elvorysa.Contracts;
using MediatR;

namespace Elvorysa.Application.Payments;

public sealed class RazorpayCheckoutOptions
{
    public bool Enabled { get; set; }
    public bool CouponsEnabled { get; set; }
    public bool AutomaticPromotionsEnabled {get;set;}
    public bool BundlesEnabled {get;set;}
    public bool WalletRedemptionEnabled {get;set;}
    public bool GiftCardRedemptionEnabled {get;set;}
    public bool LoyaltyRedemptionEnabled {get;set;}
    public bool FullCreditCheckoutEnabled {get;set;}
    public decimal? LoyaltyRupeesPerPoint {get;set;}
    public bool ReconciliationEnabled { get; set; } = true;
    public string Mode { get; set; } = "Test";
}
public sealed record GatewayOrder(string Id, long Amount, string Currency, string Receipt, string Status);
public sealed record GatewayPayment(string Id, string OrderId, long Amount, string Currency, string Status, bool Captured, long AmountRefunded);

public interface IRazorpayApi
{
    Task<GatewayOrder> CreateOrderAsync(RazorpayCredentials credentials, long amount, string receipt, CancellationToken ct);
    Task<GatewayOrder> GetOrderAsync(RazorpayCredentials credentials, string id, CancellationToken ct);
    Task<IReadOnlyList<GatewayPayment>> GetOrderPaymentsAsync(RazorpayCredentials credentials,string orderId,CancellationToken ct);
    Task<GatewayRefund> CreateRefundAsync(RazorpayCredentials credentials,string paymentId,long amount,string receipt,CancellationToken ct);
    Task<GatewayRefund> GetRefundAsync(RazorpayCredentials credentials,string paymentId,string refundId,CancellationToken ct);
    Task<GatewayPayment> GetPaymentAsync(RazorpayCredentials credentials, string id, CancellationToken ct);
}
public static class RazorpayPaymentRules
{
    public static long ToMinor(decimal amount)
    {
        if (amount < 1m || amount > long.MaxValue / 100m || decimal.Round(amount, 2) != amount)
            throw new GatewayConfigurationException("Invalid INR payment amount.");
        return checked((long)(amount * 100m));
    }
    public static bool ValidId(string? id, string prefix) => id is not null && id.Length > prefix.Length && id.Length <= 100 &&
        id.StartsWith(prefix, StringComparison.Ordinal) && id[prefix.Length..].All(char.IsAsciiLetterOrDigit);
    public static bool VerifyCheckout(string storedOrderId, string paymentId, string signature, string secret) =>
        ValidId(storedOrderId, "order_") && ValidId(paymentId, "pay_") &&
        RazorpayWebhookSignature.Verify(Encoding.UTF8.GetBytes(storedOrderId + "|" + paymentId), signature, secret);
    public static void ValidateOrder(GatewayOrder value, long amount, string receipt)
    {
        if (!ValidId(value.Id, "order_") || value.Amount != amount || value.Currency != "INR" || value.Receipt != receipt)
            throw new GatewayConfigurationException("Gateway order does not match the local payment.", 409);
    }
    public static void ValidatePayment(GatewayPayment value, string paymentId, string orderId, long amount)
    {
        if (value.Id != paymentId || value.OrderId != orderId || value.Amount != amount || value.Currency != "INR" || value.AmountRefunded != 0)
            throw new GatewayConfigurationException("Gateway payment does not match the payable order or has refunds requiring review.", 409);
    }
}
public interface IRazorpayPayments
{
    Task<RazorpayCheckoutSession> CreateAsync(Guid orderId, Guid actor, CancellationToken ct);
    Task<RazorpayPaymentStatus> VerifyAsync(Guid orderId, Guid actor, VerifyRazorpayPaymentRequest input, CancellationToken ct);
    Task<RazorpayOrderReview> ReviewOrderAsync(Guid paymentId,CancellationToken ct);
    Task<RazorpayPaymentStatus> ReconcileAsync(Guid paymentId, string gatewayPaymentId, CancellationToken ct);
    Task ReconcilePaymentEvent(Guid eventId, CancellationToken ct);
    Task<PageResult<RazorpayPaymentSummary>> ListAsync(RazorpayPaymentSearch search, CancellationToken ct);
    Task<RazorpayPaymentStatus> StatusAsync(Guid orderId, Guid actor, CancellationToken ct);
    Task<RazorpayCheckoutSession> RecoverAsync(Guid paymentId, string gatewayOrderId, CancellationToken ct);
}
public sealed record CreateRazorpayOrderCommand(Guid OrderId, Guid Actor) : IRequest<RazorpayCheckoutSession>;
public sealed record VerifyRazorpayPaymentCommand(Guid OrderId, Guid Actor, VerifyRazorpayPaymentRequest Input) : IRequest<RazorpayPaymentStatus>;
public sealed record ReconcileRazorpayPaymentCommand(Guid PaymentId, string GatewayPaymentId) : IRequest<RazorpayPaymentStatus>;
public sealed record ReviewRazorpayOrderCommand(Guid PaymentId):IRequest<RazorpayOrderReview>;
public sealed record ListRazorpayPaymentsQuery(RazorpayPaymentSearch Search) : IRequest<PageResult<RazorpayPaymentSummary>>;
public sealed record RazorpayPaymentStatusQuery(Guid OrderId, Guid Actor) : IRequest<RazorpayPaymentStatus>;
public sealed record RecoverRazorpayOrderCommand(Guid PaymentId, string GatewayOrderId) : IRequest<RazorpayCheckoutSession>;

public sealed class RazorpayPaymentHandlers(IRazorpayPayments payments) :
    IRequestHandler<CreateRazorpayOrderCommand, RazorpayCheckoutSession>,
    IRequestHandler<VerifyRazorpayPaymentCommand, RazorpayPaymentStatus>,
    IRequestHandler<ReconcileRazorpayPaymentCommand, RazorpayPaymentStatus>,
    IRequestHandler<ReviewRazorpayOrderCommand,RazorpayOrderReview>,
    IRequestHandler<ListRazorpayPaymentsQuery, PageResult<RazorpayPaymentSummary>>,
    IRequestHandler<RazorpayPaymentStatusQuery, RazorpayPaymentStatus>,
    IRequestHandler<RecoverRazorpayOrderCommand, RazorpayCheckoutSession>
{
    public Task<RazorpayCheckoutSession> Handle(CreateRazorpayOrderCommand x, CancellationToken ct) => payments.CreateAsync(x.OrderId, x.Actor, ct);
    public Task<RazorpayPaymentStatus> Handle(VerifyRazorpayPaymentCommand x, CancellationToken ct) => payments.VerifyAsync(x.OrderId, x.Actor, x.Input, ct);
    public Task<RazorpayPaymentStatus> Handle(ReconcileRazorpayPaymentCommand x, CancellationToken ct) => payments.ReconcileAsync(x.PaymentId, x.GatewayPaymentId, ct);
    public Task<RazorpayOrderReview> Handle(ReviewRazorpayOrderCommand x,CancellationToken ct)=>payments.ReviewOrderAsync(x.PaymentId,ct);
    public Task<PageResult<RazorpayPaymentSummary>> Handle(ListRazorpayPaymentsQuery x, CancellationToken ct) => payments.ListAsync(x.Search, ct);
    public Task<RazorpayPaymentStatus> Handle(RazorpayPaymentStatusQuery x, CancellationToken ct) => payments.StatusAsync(x.OrderId, x.Actor, ct);
    public Task<RazorpayCheckoutSession> Handle(RecoverRazorpayOrderCommand x, CancellationToken ct) => payments.RecoverAsync(x.PaymentId, x.GatewayOrderId, ct);
}
