namespace Elvorysa.Domain.Returns;

public sealed class ReturnRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }
    public string ReturnNumber { get; set; } = "";
    public Guid OrderId { get; set; }
    public Guid? UserId { get; set; }
    public string Reason { get; set; } = "";
    public string? Description { get; set; }
    public string Status { get; set; } = "Requested";
    public DateTimeOffset RequestedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid? ApprovedBy { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
}

public sealed class ReturnItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid ReturnRequestId { get; set; }
    public Guid OrderItemId { get; set; }
    public int Quantity { get; set; }
    public string? Condition { get; set; }
    public decimal RefundAmount { get; set; }
    public string? TenderAllocationJson {get;set;}
    public bool Restock { get; set; }
    public string Status { get; set; } = "Pending";
}

public sealed class ReturnImage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid ReturnRequestId { get; set; }
    public string ImageUrl { get; set; } = "";
}

public sealed class Refund
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid ReturnRequestId { get; set; }
    public Guid? PaymentId { get; set; }
    public string Method { get; set; } = "";
    public decimal Amount { get; set; }
    public string? GatewayRefundId { get; set; }
    public string? TenderAllocationJson {get;set;}
    public string Status { get; set; } = "Pending";
    public Guid? ApprovedBy { get; set; }
    public DateTimeOffset? RefundedAt { get; set; }
}
