namespace Elvorysa.Contracts;

public sealed record GstInvoiceSeller(string LegalName,string TradeName,string Gstin,string Address,string City,string StateCode,string PostalCode,string Prefix,bool ShippingGstInclusiveApproved=false);
public sealed record GstInvoiceBuyer(string Name,string Address,string City,string State,string StateCode,string PostalCode);
public sealed record GstInvoiceLine(Guid OrderItemId,string Sku,string Name,string Hsn,int Quantity,decimal UnitPrice,decimal Discount,decimal Taxable,decimal Rate,decimal Cgst,decimal Sgst,decimal Igst,decimal Total);
public sealed record GstInvoiceData(int Version,string OrderNumber,GstInvoiceLine[] Lines,decimal Subtotal,decimal Discount,decimal Taxable,decimal Cgst,decimal Sgst,decimal Igst,decimal Total,decimal? GatewayPaid=null,decimal WalletPaid=0,decimal GiftCardPaid=0,decimal LoyaltyPaid=0,decimal ShippingGross=0);
public sealed record GstInvoiceDocument(Guid Id,string Number,DateTimeOffset IssuedAt,GstInvoiceSeller Seller,GstInvoiceBuyer Buyer,GstInvoiceData Data,string? OriginalInvoiceNumber=null,DateTimeOffset? OriginalInvoiceDate=null,Guid? RefundId=null);
public sealed record GstInvoicePdf(string FileName,byte[] Content);
public sealed record GstCreditPreview(Guid RefundId,string InvoiceNumber,DateTimeOffset RefundedAt,decimal RefundAmount,string Status,decimal? Taxable=null,decimal? Cgst=null,decimal? Sgst=null,decimal? Igst=null,string? CreditNoteNumber=null,bool CanIssue=false);
public sealed record IssueGstInvoiceRequest(Guid OrderId);

public sealed record TestReceiptLine(string Name,string Sku,int Quantity,decimal UnitPrice,decimal Discount,decimal Tax,decimal Total);
public sealed record TestPaymentReceipt(string OrderNumber,DateTimeOffset PaidAt,string PaymentReference,TestReceiptLine[] Items,decimal Subtotal,decimal Discount,decimal Tax,decimal Shipping,decimal Wallet,decimal GiftCard,decimal Loyalty,decimal PaidAmount);
