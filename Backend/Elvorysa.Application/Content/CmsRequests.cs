using Elvorysa.Contracts;
using FluentValidation;
using MediatR;

namespace Elvorysa.Application.Content;
public sealed record SavedCmsImage(string Extension, string ContentType, long SizeBytes);
public interface ICmsImageStore
{
    Task<SavedCmsImage> SaveAsync(Guid id, byte[] bytes, CancellationToken ct);
}
public interface ICmsService
{
    Task<PageResult<CmsMediaDto>> Media(CmsSearch search, CancellationToken ct);
    Task<PageResult<CmsMediaDto>> ProductGallery(CmsSearch search, CancellationToken ct);
    Task<CmsMediaDto> Upload(CmsMediaUpload input, Guid actor, CancellationToken ct);
    Task<PageResult<CmsBannerDto>> Banners(CmsSearch search, CancellationToken ct);
    Task<CmsBannerDto> SaveBanner(Guid? id, CmsBannerInput input, Guid actor, CancellationToken ct);
    Task<PageResult<CmsCollectionDto>> Collections(CmsSearch search, CancellationToken ct);
    Task<CmsCollectionDto> SaveCollection(Guid? id, CmsCollectionInput input, Guid actor, CancellationToken ct);
    Task<PageResult<CmsSectionDto>> Sections(CmsSearch search, CancellationToken ct);
    Task<CmsSectionDto> SaveSection(Guid? id, CmsSectionInput input, Guid actor, CancellationToken ct);
    Task<PageResult<CmsOption>> Options(string kind, CmsSearch search, CancellationToken ct);
    Task<CmsOption[]> SelectedOptions(string kind,Guid[] ids,CancellationToken ct);
    Task Delete(string kind, Guid id, Guid actor, CancellationToken ct);
    Task<CmsHomepage> Homepage(CancellationToken ct);
    Task<PageResult<CmsOption>> PublicCollections(CmsSearch search, CancellationToken ct);
    Task<CmsPublicCollection> PublicCollection(string slug, CancellationToken ct);
}
public sealed record CmsMediaQuery(CmsSearch Search) : IRequest<PageResult<CmsMediaDto>>;
public sealed record CmsProductGalleryQuery(CmsSearch Search) : IRequest<PageResult<CmsMediaDto>>;
public sealed record CmsUploadCommand(CmsMediaUpload Input, Guid Actor) : IRequest<CmsMediaDto>;
public sealed record CmsBannersQuery(CmsSearch Search) : IRequest<PageResult<CmsBannerDto>>;
public sealed record CmsSaveBannerCommand(Guid? Id, CmsBannerInput Input, Guid Actor) : IRequest<CmsBannerDto>;
public sealed record CmsCollectionsQuery(CmsSearch Search) : IRequest<PageResult<CmsCollectionDto>>;
public sealed record CmsSaveCollectionCommand(Guid? Id, CmsCollectionInput Input, Guid Actor) : IRequest<CmsCollectionDto>;
public sealed record CmsSectionsQuery(CmsSearch Search) : IRequest<PageResult<CmsSectionDto>>;
public sealed record CmsSaveSectionCommand(Guid? Id, CmsSectionInput Input, Guid Actor) : IRequest<CmsSectionDto>;
public sealed record CmsOptionsQuery(string Kind, CmsSearch Search) : IRequest<PageResult<CmsOption>>;
public sealed record CmsSelectedOptionsQuery(string Kind,Guid[] Ids):IRequest<CmsOption[]>;
public sealed record CmsDeleteCommand(string Kind, Guid Id, Guid Actor) : IRequest;
public sealed record CmsHomepageQuery : IRequest<CmsHomepage>;
public sealed record CmsPublicCollectionsQuery(CmsSearch Search) : IRequest<PageResult<CmsOption>>;
public sealed record CmsPublicCollectionQuery(string Slug) : IRequest<CmsPublicCollection>;

public sealed class CmsHandlers(ICmsService service) :
    IRequestHandler<CmsMediaQuery,PageResult<CmsMediaDto>>, IRequestHandler<CmsProductGalleryQuery,PageResult<CmsMediaDto>>, IRequestHandler<CmsUploadCommand,CmsMediaDto>,
    IRequestHandler<CmsBannersQuery,PageResult<CmsBannerDto>>, IRequestHandler<CmsSaveBannerCommand,CmsBannerDto>,
    IRequestHandler<CmsCollectionsQuery,PageResult<CmsCollectionDto>>, IRequestHandler<CmsSaveCollectionCommand,CmsCollectionDto>,
    IRequestHandler<CmsSectionsQuery,PageResult<CmsSectionDto>>, IRequestHandler<CmsSaveSectionCommand,CmsSectionDto>,
    IRequestHandler<CmsOptionsQuery,PageResult<CmsOption>>, IRequestHandler<CmsSelectedOptionsQuery,CmsOption[]>, IRequestHandler<CmsDeleteCommand>,
    IRequestHandler<CmsHomepageQuery,CmsHomepage>, IRequestHandler<CmsPublicCollectionsQuery,PageResult<CmsOption>>,
    IRequestHandler<CmsPublicCollectionQuery,CmsPublicCollection>
{
    public Task<PageResult<CmsMediaDto>> Handle(CmsMediaQuery x,CancellationToken ct)=>service.Media(x.Search,ct);
    public Task<PageResult<CmsMediaDto>> Handle(CmsProductGalleryQuery x,CancellationToken ct)=>service.ProductGallery(x.Search,ct);
    public Task<CmsMediaDto> Handle(CmsUploadCommand x,CancellationToken ct)=>service.Upload(x.Input,x.Actor,ct);
    public Task<PageResult<CmsBannerDto>> Handle(CmsBannersQuery x,CancellationToken ct)=>service.Banners(x.Search,ct);
    public Task<CmsBannerDto> Handle(CmsSaveBannerCommand x,CancellationToken ct)=>service.SaveBanner(x.Id,x.Input,x.Actor,ct);
    public Task<PageResult<CmsCollectionDto>> Handle(CmsCollectionsQuery x,CancellationToken ct)=>service.Collections(x.Search,ct);
    public Task<CmsCollectionDto> Handle(CmsSaveCollectionCommand x,CancellationToken ct)=>service.SaveCollection(x.Id,x.Input,x.Actor,ct);
    public Task<PageResult<CmsSectionDto>> Handle(CmsSectionsQuery x,CancellationToken ct)=>service.Sections(x.Search,ct);
    public Task<CmsSectionDto> Handle(CmsSaveSectionCommand x,CancellationToken ct)=>service.SaveSection(x.Id,x.Input,x.Actor,ct);
    public Task<PageResult<CmsOption>> Handle(CmsOptionsQuery x,CancellationToken ct)=>service.Options(x.Kind,x.Search,ct);
    public Task<CmsOption[]> Handle(CmsSelectedOptionsQuery x,CancellationToken ct)=>service.SelectedOptions(x.Kind,x.Ids,ct);
    public Task Handle(CmsDeleteCommand x,CancellationToken ct)=>service.Delete(x.Kind,x.Id,x.Actor,ct);
    public Task<CmsHomepage> Handle(CmsHomepageQuery x,CancellationToken ct)=>service.Homepage(ct);
    public Task<PageResult<CmsOption>> Handle(CmsPublicCollectionsQuery x,CancellationToken ct)=>service.PublicCollections(x.Search,ct);
    public Task<CmsPublicCollection> Handle(CmsPublicCollectionQuery x,CancellationToken ct)=>service.PublicCollection(x.Slug,ct);
}
public sealed class CmsSearchValidator : AbstractValidator<CmsSearch>
{
    public CmsSearchValidator(){RuleFor(x=>x.Query).MaximumLength(200);RuleFor(x=>x.Page).InclusiveBetween(1,10000);RuleFor(x=>x.PageSize).InclusiveBetween(1,100);}
}
public sealed class CmsMediaUploadValidator : AbstractValidator<CmsMediaUpload>
{
    public CmsMediaUploadValidator(){RuleFor(x=>x.Name).NotEmpty().MaximumLength(250);RuleFor(x=>x.Content).Must(x=>x is {Length:>0 and <=2097152}).WithMessage("Image must be at most 2 MB.");}
}
public static class CmsRules
{
    public static bool Link(string? value)=>string.IsNullOrWhiteSpace(value)||(value.Length<=1000&&value.StartsWith('/')&&!value.StartsWith("//")&&!value.Contains('\\')&&!value.Any(char.IsControl)&&!value.Contains('%'));
    public static bool Items(Guid[]? ids,int max)=>ids is not null&&ids.Length<=max&&ids.All(x=>x!=Guid.Empty)&&ids.Distinct().Count()==ids.Length;
}
public sealed class CmsBannerValidator : AbstractValidator<CmsBannerInput>
{
    public CmsBannerValidator(){RuleFor(x=>x.Title).NotEmpty().MaximumLength(200);RuleFor(x=>x.Subtitle).MaximumLength(500);RuleFor(x=>x.DesktopImageUrl).NotEmpty().MaximumLength(500);RuleFor(x=>x.MobileImageUrl).MaximumLength(500);RuleFor(x=>x.RedirectUrl).Must(CmsRules.Link).WithMessage("Use an internal storefront path.");RuleFor(x=>x).Must(x=>!x.StartsAt.HasValue||!x.ExpiresAt.HasValue||x.ExpiresAt>x.StartsAt).WithMessage("Expiry must follow start.");}
}
public sealed class CmsCollectionValidator : AbstractValidator<CmsCollectionInput>
{
    public CmsCollectionValidator(){RuleFor(x=>x.Name).NotEmpty().MaximumLength(160);RuleFor(x=>x.Slug).NotEmpty().MaximumLength(180).Matches("^[a-z0-9]+(?:-[a-z0-9]+)*$");RuleFor(x=>x.Description).MaximumLength(4000);RuleFor(x=>x.ImageUrl).MaximumLength(500);RuleFor(x=>x.DisplayOrder).InclusiveBetween(0,100000);RuleFor(x=>x.ProductIds).Must(x=>CmsRules.Items(x,100)).WithMessage("Select up to 100 distinct products.");}
}
public sealed class CmsSectionValidator : AbstractValidator<CmsSectionInput>
{
    public CmsSectionValidator(){RuleFor(x=>x.Type).Must(x=>x is "hero" or "products" or "categories" or "brands" or "collections");RuleFor(x=>x.Title).NotEmpty().MaximumLength(200);RuleFor(x=>x.Subtitle).MaximumLength(500);RuleFor(x=>x.DisplayOrder).InclusiveBetween(0,100000);RuleFor(x=>x.ItemIds).Must(x=>CmsRules.Items(x,24)).WithMessage("Select up to 24 distinct items.");}
}
