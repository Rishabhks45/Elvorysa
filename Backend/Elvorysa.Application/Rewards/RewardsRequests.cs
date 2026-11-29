using Elvorysa.Contracts;
using FluentValidation;
using MediatR;
namespace Elvorysa.Application.Rewards;
public interface IRewardsService
{
    Task<CustomerRewardsDto> Balance(Guid actor,CancellationToken ct);
    Task<PageResult<RewardHistoryDto>> History(Guid actor,RewardsSearch s,CancellationToken ct);
    Task<PageResult<LoyaltyCustomerDto>> Customers(RewardsSearch s,CancellationToken ct);
    Task<LoyaltyCustomerDto> Adjust(LoyaltyAdjustmentRequest input,Guid actor,CancellationToken ct);
    Task<PageResult<GiftCardAdminDto>> GiftCards(RewardsSearch s,CancellationToken ct);
    Task<PageResult<RewardHistoryDto>> GiftHistory(Guid id,RewardsSearch s,CancellationToken ct);
}
public sealed record RewardsBalanceQuery(Guid Actor):IRequest<CustomerRewardsDto>;
public sealed record RewardsHistoryQuery(Guid Actor,RewardsSearch Search):IRequest<PageResult<RewardHistoryDto>>;
public sealed record LoyaltyCustomersQuery(RewardsSearch Search):IRequest<PageResult<LoyaltyCustomerDto>>;
public sealed record AdjustLoyaltyCommand(LoyaltyAdjustmentRequest Input,Guid Actor):IRequest<LoyaltyCustomerDto>;
public sealed record GiftCardsQuery(RewardsSearch Search):IRequest<PageResult<GiftCardAdminDto>>;
public sealed record GiftHistoryQuery(Guid Id,RewardsSearch Search):IRequest<PageResult<RewardHistoryDto>>;
public sealed class RewardsHandlers(IRewardsService service):
    IRequestHandler<RewardsBalanceQuery,CustomerRewardsDto>,
    IRequestHandler<RewardsHistoryQuery,PageResult<RewardHistoryDto>>,
    IRequestHandler<LoyaltyCustomersQuery,PageResult<LoyaltyCustomerDto>>,
    IRequestHandler<AdjustLoyaltyCommand,LoyaltyCustomerDto>,
    IRequestHandler<GiftCardsQuery,PageResult<GiftCardAdminDto>>,
    IRequestHandler<GiftHistoryQuery,PageResult<RewardHistoryDto>>
{
    public Task<CustomerRewardsDto> Handle(RewardsBalanceQuery x,CancellationToken ct)=>service.Balance(x.Actor,ct);
    public Task<PageResult<RewardHistoryDto>> Handle(RewardsHistoryQuery x,CancellationToken ct)=>service.History(x.Actor,x.Search,ct);
    public Task<PageResult<LoyaltyCustomerDto>> Handle(LoyaltyCustomersQuery x,CancellationToken ct)=>service.Customers(x.Search,ct);
    public Task<LoyaltyCustomerDto> Handle(AdjustLoyaltyCommand x,CancellationToken ct)=>service.Adjust(x.Input,x.Actor,ct);
    public Task<PageResult<GiftCardAdminDto>> Handle(GiftCardsQuery x,CancellationToken ct)=>service.GiftCards(x.Search,ct);
    public Task<PageResult<RewardHistoryDto>> Handle(GiftHistoryQuery x,CancellationToken ct)=>service.GiftHistory(x.Id,x.Search,ct);
}
public sealed class RewardsSearchValidator:AbstractValidator<RewardsSearch>
{
    public RewardsSearchValidator(){RuleFor(x=>x.Query).MaximumLength(200);RuleFor(x=>x.Page).InclusiveBetween(1,10000);RuleFor(x=>x.PageSize).InclusiveBetween(1,100);}
}
public sealed class LoyaltyAdjustmentValidator:AbstractValidator<LoyaltyAdjustmentRequest>
{
    public LoyaltyAdjustmentValidator(){RuleFor(x=>x.RequestId).NotEmpty();RuleFor(x=>x.UserId).NotEmpty();RuleFor(x=>x.Points).InclusiveBetween(-100000L,100000L).NotEqual(0L);RuleFor(x=>x.Reason).NotEmpty().MaximumLength(500);}
}
