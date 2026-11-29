namespace Elvorysa.Contracts;
public sealed record RewardsSearch(string? Query=null,int Page=1,int PageSize=24);
public sealed record CustomerRewardsDto(decimal WalletBalance,bool WalletActive,long AvailablePoints,long LifetimePoints,bool CheckoutRedemptionEnabled);
public sealed record RewardHistoryDto(Guid Id,DateTimeOffset CreatedAt,string Kind,string Type,decimal? Amount,long? Points,string? Description,Guid? ReferenceId);
public sealed record LoyaltyCustomerDto(Guid UserId,string Name,string Email,long AvailablePoints,long LifetimePoints,decimal WalletBalance=0,bool WalletActive=false);
public sealed record LoyaltyAdjustmentRequest(Guid RequestId,Guid UserId,long Points,string Reason);
public sealed record GiftCardAdminDto(Guid Id,decimal InitialAmount,decimal RemainingAmount,DateTimeOffset? ExpiresAt,string Status,DateTimeOffset CreatedAt);

public sealed record WalletAdjustmentRequest(Guid RequestId,Guid UserId,decimal Amount,string Reason);
public sealed record IssueGiftCardRequest(Guid RequestId,Guid UserId,decimal Amount,DateTimeOffset ExpiresAt,string Reason);
public sealed record IssuedGiftCardDto(Guid Id,string Code,decimal Amount,DateTimeOffset ExpiresAt);
public sealed record RewardsAdminCapabilities(bool WalletAdjustmentsEnabled,bool GiftCardIssuanceEnabled);
