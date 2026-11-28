namespace Elvorysa.Domain.Fulfillment;

public sealed class Payment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid OrderId { get; set; }
    public string Method { get; set; } = "";
    public string? Gateway { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = "Pending";
    public string? TransactionId { get; set; }
    public string? GatewayOrderId { get; set; }
    public DateTimeOffset? PaidAt { get; set; }
    public string Currency { get; set; } = "INR";
}

public sealed class PaymentTransaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid PaymentId { get; set; }
    public string Type { get; set; } = "";
    public string? GatewayReference { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = "";
    public string? ResponseJson { get; set; }
}

public sealed class Shipment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid OrderId { get; set; }
    public string? Courier { get; set; }
    public string? TrackingNumber { get; set; }
    public string? Awb { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTimeOffset? ShippedAt { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }
}

public sealed class ShipmentItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid ShipmentId { get; set; }
    public Guid OrderItemId { get; set; }
    public int Quantity { get; set; }
}

public sealed class ShipmentTrackingHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid ShipmentId { get; set; }
    public string Status { get; set; } = "";
    public string? Location { get; set; }
    public string? Description { get; set; }
    public DateTimeOffset EventAt { get; set; }
}

public sealed class Invoice
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid OrderId { get; set; }
    public string InvoiceNumber { get; set; } = "";
    public DateTimeOffset InvoiceDate { get; set; }
    public string SellerSnapshot { get; set; } = "{}";
    public string BuyerSnapshot { get; set; } = "{}";
    public string TaxBreakdownJson { get; set; } = "{}";
    public decimal Total { get; set; }
    public string? PdfUrl { get; set; }
}
