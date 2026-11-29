namespace Elvorysa.Contracts;

public sealed record FinanceSearch(DateOnly From,DateOnly To,PaymentGatewayMode Mode=PaymentGatewayMode.Live,int Page=1,int PageSize=24,string? Query=null);
public sealed record FinanceTotals(decimal Captured,decimal Refunded,decimal NetReceipts,int PaidOrders,int Customers,decimal AveragePaidOrder,decimal GrossSettled=0,decimal CreditsApplied=0,decimal CreditsRefunded=0,int SettledOrders=0,decimal WalletRefunded=0,decimal LoyaltyRefunded=0,decimal GiftCardRefunded=0);
public sealed record FinancePeriod(string Label,decimal Captured,decimal Refunded,decimal NetReceipts,int PaidOrders);
public sealed record FinanceOverview(FinanceTotals Totals,FinancePeriod[] Periods,PaymentGatewayMode Mode);
public sealed record FinanceSale(Guid OrderId,string OrderNumber,DateTimeOffset PaidAt,decimal Subtotal,decimal Tax,decimal Shipping,decimal Discount,decimal Captured,decimal LifetimeRefunded,string PaymentStatus,decimal StoreCreditsApplied=0,decimal InternalRefunded=0,string PaymentMethod="Razorpay",decimal WalletRefunded=0,decimal LoyaltyRefunded=0,decimal GiftCardRefunded=0);
public sealed record FinanceProduct(string Sku,string ProductName,string BrandName,int Units,decimal GrossLineTotal,decimal Tax);
public sealed record FinanceCustomer(Guid? UserId,string Name,int PaidOrders,decimal Captured,DateTimeOffset LastPaidAt,decimal CreditsApplied=0,decimal GrossSettled=0);
public sealed record FinanceInvoice(Guid Id,Guid OrderId,string OrderNumber,string InvoiceNumber,DateTimeOffset InvoiceDate,decimal Total);
public sealed record FinanceInvoicePreview(Guid OrderId,string OrderNumber,DateTimeOffset PaidAt,decimal Subtotal,decimal Tax,decimal Shipping,decimal Discount,decimal Total,FinanceInvoiceLine[] Items);
public sealed record FinanceInvoiceLine(string Sku,string Name,int Quantity,decimal UnitPrice,decimal Discount,decimal TaxRate,decimal TaxAmount,decimal Total);
