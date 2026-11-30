namespace Elvorysa.Contracts;
public sealed record FulfillmentOrderDto(Guid Id,string OrderNumber,string OrderStatus,string PaymentStatus,decimal Total,string? Courier,string? TrackingNumber,DateTimeOffset CreatedAt);
public sealed record FulfillmentTransitionRequest(string Status,string? Courier=null,string? TrackingNumber=null);
public sealed record ReturnableItemDto(Guid Id,string ProductName,string Sku,int PurchasedQuantity,int ReturnableQuantity);
public sealed record RequestReturnInput(Guid RequestId,Guid OrderId,Guid OrderItemId,int Quantity,string Reason);
public sealed record ReturnRecordDto(Guid Id,string ReturnNumber,string OrderNumber,string ProductName,string Sku,int Quantity,string Reason,string Status,decimal RefundAmount,bool Restock,string? Condition,Guid? OrderId=null,string? ProductSlug=null,string? ImageUrl=null,DateTimeOffset? RequestedAt=null,CustomerRefundRecord[]? Refunds=null);
// The amount is the recorded settlement for this method, not the entire return
// value for a mixed-tender refund. Never expose provider credentials or raw plans.
public sealed record CustomerRefundRecord(string Method,decimal Amount,string Status,DateTimeOffset? RefundedAt);
public sealed record ReturnTransitionInput(string Status,string? Condition=null);

public sealed record StaffOrderNotificationDto(Guid Id,string Kind,Guid OrderId,string OrderNumber,string Title,DateTimeOffset At);

public sealed record StaffOrderHistoryDto(string? PreviousStatus,string Status,string? Remarks,DateTimeOffset At);
public sealed record StaffOrderDetailDto(CheckoutOrderDto Order,ReturnRecordDto[] Returns,StaffOrderHistoryDto[] History);
