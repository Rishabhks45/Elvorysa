namespace Elvorysa.Contracts;

public sealed record RazorpayCheckoutSession(Guid OrderId, Guid PaymentId, PaymentGatewayMode Mode, string KeyId, string GatewayOrderId, long AmountMinor, string Currency);
public sealed record VerifyRazorpayPaymentRequest(string RazorpayOrderId, string RazorpayPaymentId, string RazorpaySignature);
public sealed record RazorpayPaymentStatus(Guid OrderId, Guid PaymentId, PaymentGatewayMode Mode, string GatewayOrderId, string? GatewayPaymentId, decimal Amount, string Currency, string Status);
public sealed record ReconcileRazorpayPaymentRequest(string GatewayPaymentId);
public sealed record RazorpayPaymentSearch(int Page = 1, int PageSize = 24);
public sealed record RazorpayPaymentSummary(Guid PaymentId, Guid OrderId, string OrderNumber, string Status, decimal Amount, string Currency, string? GatewayOrderId, string? GatewayPaymentId, DateTimeOffset CreatedAt,DateTimeOffset? CancellationRequestedAt=null,PaymentGatewayMode? Mode=null);

public sealed record RazorpayOrderReview(string GatewayOrderStatus,int Attempts,int FailedAttempts,string Outcome);
