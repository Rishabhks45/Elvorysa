namespace Elvorysa.Contracts;
public sealed record CheckoutLine(Guid VariantId,int Quantity);
public sealed record CheckoutShippingMethod(Guid Id,string Name,decimal Charge,decimal? FreeShippingThreshold,int? EstimatedDays);
public sealed record CheckoutAddress(string FullName,string Mobile,string AddressLine1,string? AddressLine2,string City,string State,string PostalCode);
public sealed record CheckoutQuoteRequest(IReadOnlyList<CheckoutLine> Items,Guid ShippingMethodId,string? CouponCode=null,Guid? BundleId=null,int BundleQuantity=1,decimal WalletAmount=0,string? GiftCardCode=null,decimal GiftCardAmount=0);
public sealed record CheckoutQuoteLine(Guid VariantId,string ProductName,string Sku,int Quantity,decimal UnitPrice,decimal TaxRate,decimal TaxAmount,decimal Total,decimal Discount=0);
public sealed record CheckoutQuote(IReadOnlyList<CheckoutQuoteLine> Items,decimal Subtotal,decimal Tax,decimal Shipping,decimal Total,decimal Discount=0,string? CouponCode=null,bool AutomaticPromotion=false,BundleCheckoutSnapshot? Bundle=null,decimal WalletAmount=0,decimal GiftCardAmount=0);
public sealed record PlaceCheckoutOrderRequest(Guid RequestId,IReadOnlyList<CheckoutLine> Items,Guid ShippingMethodId,CheckoutAddress Address,decimal ExpectedTotal,Guid? CartId=null,string? CouponCode=null,Guid? BundleId=null,int BundleQuantity=1,BundleCheckoutSnapshot? ExpectedBundle=null,decimal WalletAmount=0,string? GiftCardCode=null,decimal GiftCardAmount=0);
public sealed record CheckoutOrderDto(Guid OrderId,string OrderNumber,string OrderStatus,string PaymentStatus,decimal Total,IReadOnlyList<CheckoutQuoteLine> Items,decimal Subtotal,decimal Tax,decimal Shipping,DateTimeOffset? CreatedAt=null,decimal Discount=0,string? CouponCode=null,BundleCheckoutSnapshot? Bundle=null,decimal WalletAmount=0,decimal GiftCardAmount=0);
public sealed record CheckoutAvailability(bool Enabled,PaymentGatewayMode Mode,IReadOnlyList<CheckoutShippingMethod> ShippingMethods,bool CouponsEnabled=false,bool BundlesEnabled=false,bool WalletRedemptionEnabled=false,bool GiftCardRedemptionEnabled=false);

public sealed record BundleCheckoutSnapshot(Guid Id,string Name,int Quantity,decimal UnitPrice,CheckoutLine[] Components);
