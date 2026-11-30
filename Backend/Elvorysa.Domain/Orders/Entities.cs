namespace Elvorysa.Domain.Orders;

public sealed class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }
    public string OrderNumber { get; set; } = "";
    public Guid? UserId { get; set; }
    public string OrderStatus { get; set; } = "Pending";
    public string PaymentStatus { get; set; } = "Pending";
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Tax { get; set; }
    public decimal Shipping { get; set; }
    public decimal Wallet { get; set; }
    public decimal Loyalty { get; set; }
    public decimal GiftCardAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public string? CouponCode { get; set; }
    public string? GstSellerSnapshot { get; set; }
    public int? ReturnWindowDays {get;set;}
    public DateTimeOffset? CancellationRequestedAt {get;set;}
    public string? BundleSnapshot {get;set;}
    public string? TenderAllocationJson {get;set;}
    public DateTimeOffset PlacedAt { get; set; } = DateTimeOffset.UtcNow;
    public string Currency { get; set; } = "INR";
}

public sealed class OrderItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid OrderId { get; set; }
    public Guid ProductVariantId { get; set; }
    public string ProductName { get; set; } = "";
    public string BrandName { get; set; } = "";
    public string? VariantName { get; set; }
    public string Sku { get; set; } = "";
    public string? HsnSnapshot { get; set; }
    public int? ReturnWindowDaysSnapshot { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Discount { get; set; }
    public decimal TaxRate { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal Total { get; set; }
}

public sealed class OrderAddress
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid OrderId { get; set; }
    public string Type { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Mobile { get; set; } = "";
    public string AddressLine1 { get; set; } = "";
    public string? AddressLine2 { get; set; }
    public string City { get; set; } = "";
    public string State { get; set; } = "";
    public string Country { get; set; } = "IN";
    public string PostalCode { get; set; } = "";
}

public sealed class OrderStatusHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid OrderId { get; set; }
    public string? PreviousStatus { get; set; }
    public string NewStatus { get; set; } = "";
    public string? Remarks { get; set; }
    public Guid? ChangedBy { get; set; }
}

public sealed class OrderNote
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid OrderId { get; set; }
    public Guid? UserId { get; set; }
    public string Note { get; set; } = "";
    public bool IsInternal { get; set; } = true;
}
