namespace Elvorysa.Domain.Rewards;
public sealed class LoyaltyPointLot
{
    public Guid Id {get;set;}=Guid.NewGuid();
    public Guid LoyaltyAccountId {get;set;}
    public Guid? SourceTransactionId {get;set;}
    public long OriginalPoints {get;set;}
    public long RemainingPoints {get;set;}
    public DateTimeOffset CreatedAt {get;set;}
    public DateTimeOffset? ExpiresAt {get;set;}
}
