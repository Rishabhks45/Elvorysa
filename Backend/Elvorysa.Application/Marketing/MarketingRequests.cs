using Elvorysa.Contracts;
using FluentValidation;
using MediatR;

namespace Elvorysa.Application.Marketing;

public interface IMarketingService
{
    Task<PageResult<CouponDto>> Coupons(MarketingSearch s,CancellationToken ct);
    Task<CouponDto> SaveCoupon(Guid? id,CouponInput input,Guid actor,CancellationToken ct);
    Task ArchiveCoupon(Guid id,Guid actor,CancellationToken ct);
    Task<PageResult<BundleDto>> Bundles(MarketingSearch s,CancellationToken ct);
    Task<PublicOffersDto> PublicOffers(CancellationToken ct);
    Task<BundleDto> SaveBundle(Guid? id,BundleInput input,Guid actor,CancellationToken ct);
    Task ArchiveBundle(Guid id,Guid actor,CancellationToken ct);
    Task<PageResult<BundleOption>> Variants(MarketingSearch s,CancellationToken ct);
    Task<PageResult<ReviewDto>> Reviews(MarketingSearch s,CancellationToken ct);
    Task Moderate(Guid id,string status,Guid actor,CancellationToken ct);
    Task<PageResult<ReviewDto>> PublicReviews(Guid productId,MarketingSearch s,CancellationToken ct);
    Task<ReviewDto> SubmitReview(Guid productId,ReviewInput input,Guid actor,CancellationToken ct);
    Task<PageResult<AbandonedCartDto>> AbandonedCarts(MarketingSearch s,CancellationToken ct);
}
public sealed record CouponsQuery(MarketingSearch Search):IRequest<PageResult<CouponDto>>;
public sealed record SaveCouponCommand(Guid? Id,CouponInput Input,Guid Actor):IRequest<CouponDto>;
public sealed record ArchiveCouponCommand(Guid Id,Guid Actor):IRequest;
public sealed record PublicOffersQuery:IRequest<PublicOffersDto>;
public sealed record BundlesQuery(MarketingSearch Search):IRequest<PageResult<BundleDto>>;
public sealed record SaveBundleCommand(Guid? Id,BundleInput Input,Guid Actor):IRequest<BundleDto>;
public sealed record ArchiveBundleCommand(Guid Id,Guid Actor):IRequest;
public sealed record BundleVariantsQuery(MarketingSearch Search):IRequest<PageResult<BundleOption>>;
public sealed record ReviewsQuery(MarketingSearch Search):IRequest<PageResult<ReviewDto>>;
public sealed record ModerateReviewCommand(Guid Id,string Status,Guid Actor):IRequest;
public sealed record PublicReviewsQuery(Guid ProductId,MarketingSearch Search):IRequest<PageResult<ReviewDto>>;
public sealed record SubmitReviewCommand(Guid ProductId,ReviewInput Input,Guid Actor):IRequest<ReviewDto>;
public sealed record AbandonedCartsQuery(MarketingSearch Search):IRequest<PageResult<AbandonedCartDto>>;
public sealed class MarketingHandlers(IMarketingService s):
    IRequestHandler<CouponsQuery,PageResult<CouponDto>>,IRequestHandler<SaveCouponCommand,CouponDto>,IRequestHandler<ArchiveCouponCommand>,
    IRequestHandler<PublicOffersQuery,PublicOffersDto>,IRequestHandler<BundlesQuery,PageResult<BundleDto>>,IRequestHandler<SaveBundleCommand,BundleDto>,IRequestHandler<ArchiveBundleCommand>,
    IRequestHandler<BundleVariantsQuery,PageResult<BundleOption>>,IRequestHandler<ReviewsQuery,PageResult<ReviewDto>>,IRequestHandler<ModerateReviewCommand>,
    IRequestHandler<PublicReviewsQuery,PageResult<ReviewDto>>,IRequestHandler<SubmitReviewCommand,ReviewDto>,IRequestHandler<AbandonedCartsQuery,PageResult<AbandonedCartDto>>
{
    public Task<PageResult<CouponDto>> Handle(CouponsQuery x,CancellationToken ct)=>s.Coupons(x.Search,ct);
    public Task<CouponDto> Handle(SaveCouponCommand x,CancellationToken ct)=>s.SaveCoupon(x.Id,x.Input,x.Actor,ct);
    public Task Handle(ArchiveCouponCommand x,CancellationToken ct)=>s.ArchiveCoupon(x.Id,x.Actor,ct);
    public Task<PublicOffersDto> Handle(PublicOffersQuery x,CancellationToken ct)=>s.PublicOffers(ct);
    public Task<PageResult<BundleDto>> Handle(BundlesQuery x,CancellationToken ct)=>s.Bundles(x.Search,ct);
    public Task<BundleDto> Handle(SaveBundleCommand x,CancellationToken ct)=>s.SaveBundle(x.Id,x.Input,x.Actor,ct);
    public Task Handle(ArchiveBundleCommand x,CancellationToken ct)=>s.ArchiveBundle(x.Id,x.Actor,ct);
    public Task<PageResult<BundleOption>> Handle(BundleVariantsQuery x,CancellationToken ct)=>s.Variants(x.Search,ct);
    public Task<PageResult<ReviewDto>> Handle(ReviewsQuery x,CancellationToken ct)=>s.Reviews(x.Search,ct);
    public Task Handle(ModerateReviewCommand x,CancellationToken ct)=>s.Moderate(x.Id,x.Status,x.Actor,ct);
    public Task<PageResult<ReviewDto>> Handle(PublicReviewsQuery x,CancellationToken ct)=>s.PublicReviews(x.ProductId,x.Search,ct);
    public Task<ReviewDto> Handle(SubmitReviewCommand x,CancellationToken ct)=>s.SubmitReview(x.ProductId,x.Input,x.Actor,ct);
    public Task<PageResult<AbandonedCartDto>> Handle(AbandonedCartsQuery x,CancellationToken ct)=>s.AbandonedCarts(x.Search,ct);
}
public sealed class MarketingSearchValidator:AbstractValidator<MarketingSearch>
{
    public MarketingSearchValidator(){RuleFor(x=>x.Query).MaximumLength(200);RuleFor(x=>x.Page).InclusiveBetween(1,10000);RuleFor(x=>x.PageSize).InclusiveBetween(1,100);}
}
public sealed class CouponInputValidator:AbstractValidator<CouponInput>
{
    public CouponInputValidator()
    {
        RuleFor(x=>x.MinQuantity).InclusiveBetween(1,1000);
        RuleFor(x=>x.ProductIds).Must(x=>x is {Length:<=50}&&x.All(y=>y!=Guid.Empty)&&x.Distinct().Count()==x.Length);
        RuleFor(x=>x.CategoryIds).Must(x=>x is {Length:<=50}&&x.All(y=>y!=Guid.Empty)&&x.Distinct().Count()==x.Length);
        RuleFor(x=>x).Must(x=>(x.BuyQuantity is null&&x.GetQuantity is null)||(x.Automatic&&x.DiscountType=="Percentage"&&x.DiscountValue==100&&x.BuyQuantity is >=1 and <=19&&x.GetQuantity is >=1 and <=19&&x.BuyQuantity+x.GetQuantity<=20)).WithMessage("Buy/Get requires an automatic 100% reward, with a combined quantity of at most 20.");
        RuleFor(x=>x.Code).NotEmpty().MaximumLength(100).Matches("^[A-Za-z0-9_-]+$");
        RuleFor(x=>x.DiscountType).Must(x=>x is "Fixed" or "Percentage");
        RuleFor(x=>x.DiscountValue).GreaterThan(0).LessThanOrEqualTo(1000000000m).PrecisionScale(18,2,true);
        RuleFor(x=>x.DiscountValue).LessThanOrEqualTo(100).When(x=>x.DiscountType=="Percentage");
        RuleFor(x=>x.MinOrder).InclusiveBetween(0,1000000000m).PrecisionScale(18,2,true);
        RuleFor(x=>x.MaxDiscount).Must(v=>v is null||(v>0&&v<=1000000000m&&decimal.Round(v.Value,2)==v));
        RuleFor(x=>x.UsageLimit).Must(v=>v is null||v>0);
        RuleFor(x=>x.PerUserLimit).Must(v=>v is null||v>0);
        RuleFor(x=>x).Must(x=>!x.StartsAt.HasValue||!x.ExpiresAt.HasValue||x.ExpiresAt>x.StartsAt).WithMessage("Expiry must follow start.");
    }
}
public sealed class BundleInputValidator:AbstractValidator<BundleInput>
{
    public BundleInputValidator(){RuleFor(x=>x.BundlePrice).Must(v=>v is null||(v>0&&v<=1000000000m&&decimal.Round(v.Value,2)==v));RuleFor(x=>x).Must(x=>!x.IsActive||x.BundlePrice.HasValue).WithMessage("Active bundles require a price.");RuleFor(x=>x.ProductId).NotEmpty();RuleFor(x=>x.Name).NotEmpty().MaximumLength(200);RuleFor(x=>x.Items).Must(x=>x is {Length:>=1 and <=50}&&x.All(y=>y is not null&&y.VariantId!=Guid.Empty&&y.Quantity is >=1 and <=100)&&x.Select(y=>y.VariantId).Distinct().Count()==x.Length).WithMessage("Choose 1–50 distinct SKUs with valid quantities.");}
}
public sealed class ReviewInputValidator:AbstractValidator<ReviewInput>
{
    public ReviewInputValidator(){RuleFor(x=>x.Rating).InclusiveBetween(1,5);RuleFor(x=>x.Title).MaximumLength(200);RuleFor(x=>x.Comment).MaximumLength(4000);}
}
public sealed class ReviewStatusValidator:AbstractValidator<ReviewStatusInput>
{
    public ReviewStatusValidator(){RuleFor(x=>x.Status).Must(x=>x is "Approved" or "Rejected");}
}
