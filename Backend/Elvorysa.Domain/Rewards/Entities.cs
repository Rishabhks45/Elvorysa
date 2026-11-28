namespace Elvorysa.Domain.Rewards;

public sealed class Wallet
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid UserId { get; set; }
    public decimal Balance { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class WalletTransaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid WalletId { get; set; }
    public string Type { get; set; } = "";
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public string? ReferenceType { get; set; }
    public Guid? ReferenceId { get; set; }
    public string? Description { get; set; }
    public string IdempotencyKey { get; set; } = "";
}

public sealed class LoyaltyAccount
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid UserId { get; set; }
    public long AvailablePoints { get; set; }
    public long LifetimePoints { get; set; }
}

public sealed class LoyaltyTransaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid LoyaltyAccountId { get; set; }
    public string Type { get; set; } = "";
    public long Points { get; set; }
    public Guid? ReferenceId { get; set; }
    public string? ReferenceType { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public string? Description { get; set; }
    public string IdempotencyKey { get; set; } = "";
}

public sealed class GiftCard
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }
    public string CodeHash { get; set; } = "";
    public decimal InitialAmount { get; set; }
    public decimal RemainingAmount { get; set; }
    public Guid? PurchasedBy { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public string Status { get; set; } = "Active";
}

public sealed class GiftCardTransaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid GiftCardId { get; set; }
    public Guid? UserId { get; set; }
    public Guid? OrderId { get; set; }
    public decimal Amount { get; set; }
    public string Type { get; set; } = "";
    public string IdempotencyKey { get; set; } = "";
}
