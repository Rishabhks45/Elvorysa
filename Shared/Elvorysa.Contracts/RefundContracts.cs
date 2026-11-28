namespace Elvorysa.Contracts;
public sealed record RazorpayRefundDto(Guid Id,Guid ReturnRequestId,Guid PaymentId,decimal Amount,string Status,string? GatewayRefundId,DateTimeOffset? RefundedAt);
public sealed record RefundRecoveryRequest(string GatewayRefundId);
public sealed record RefundEligibleReturn(Guid Id,string ReturnNumber,string OrderNumber,decimal Amount,Guid? RefundId,string? RefundStatus);

public sealed record SubmitRefundRequest(decimal ExpectedAmount);
