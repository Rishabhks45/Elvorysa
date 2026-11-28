using Elvorysa.Contracts;
using MediatR;

namespace Elvorysa.Application.Catalog;

public sealed class CatalogException(string message, int status = 400) : Exception(message)
{
    public int Status { get; } = status;
}

public interface ICatalogManagement
{
    Task<IReadOnlyList<CategoryAdminDto>> ListCategoriesAsync(CancellationToken ct);
    Task<Guid> SaveCategoryAsync(Guid? id, CategoryInput input, Guid actor, CancellationToken ct);
    Task ArchiveCategoryAsync(Guid id, Guid actor, CancellationToken ct);
    Task<IReadOnlyList<BrandAdminDto>> ListBrandsAsync(CancellationToken ct);
    Task<Guid> SaveBrandAsync(Guid? id, BrandInput input, Guid actor, CancellationToken ct);
    Task ArchiveBrandAsync(Guid id, Guid actor, CancellationToken ct);
    Task<IReadOnlyList<AttributeAdminDto>> ListAttributesAsync(CancellationToken ct);
    Task<Guid> SaveAttributeAsync(Guid? id, AttributeInput input, Guid actor, CancellationToken ct);
    Task ArchiveAttributeAsync(Guid id, Guid actor, CancellationToken ct);
    Task<IReadOnlyList<AttributeValueAdminDto>> ListAttributeValuesAsync(CancellationToken ct);
    Task<Guid> SaveAttributeValueAsync(Guid? id, AttributeValueInput input, Guid actor, CancellationToken ct);
    Task ArchiveAttributeValueAsync(Guid id, Guid actor, CancellationToken ct);
    Task<IReadOnlyList<CategoryAttributeAdminDto>> ListCategoryAttributesAsync(CancellationToken ct);
    Task<Guid> SaveCategoryAttributeAsync(Guid? id, CategoryAttributeInput input, Guid actor, CancellationToken ct);
    Task ArchiveCategoryAttributeAsync(Guid id, Guid actor, CancellationToken ct);
    Task<IReadOnlyList<EffectiveAttributeDto>> EffectiveAttributesAsync(Guid categoryId, CancellationToken ct);
    Task<PageResult<ProductAdminSummary>> ListProductsAsync(CatalogAdminSearch search, CancellationToken ct);
    Task<ProductAdminDto> GetProductAsync(Guid id, bool includeCost, CancellationToken ct);
    Task<Guid> SaveProductAsync(Guid? id, ProductInput input, Guid actor, bool canChangeCost, CancellationToken ct);
    Task ArchiveProductAsync(Guid id, Guid actor, CancellationToken ct);
    Task<ProductImportResult> ImportProductsAsync(ProductImportRequest input, Guid actor, bool canChangeCost, CancellationToken ct);
    Task<BulkPriceResult> UpdatePricesAsync(BulkPriceRequest input, Guid actor, CancellationToken ct);
    Task<IReadOnlyList<VariantCombinationDto>> GenerateVariantsAsync(Guid categoryId, GenerateVariantsRequest input, CancellationToken ct);
    Task<PublicProductDetail> GetPublicProductAsync(string slug, CancellationToken ct);
}

public sealed record ListCategoriesQuery() : IRequest<IReadOnlyList<CategoryAdminDto>>;
public sealed record SaveCategoryCommand(Guid? Id, CategoryInput Input, Guid Actor) : IRequest<Guid>;
public sealed record ArchiveCategoryCommand(Guid Id, Guid Actor) : IRequest;
public sealed record ListBrandsQuery() : IRequest<IReadOnlyList<BrandAdminDto>>;
public sealed record SaveBrandCommand(Guid? Id, BrandInput Input, Guid Actor) : IRequest<Guid>;
public sealed record ArchiveBrandCommand(Guid Id, Guid Actor) : IRequest;
public sealed record ListAttributesQuery() : IRequest<IReadOnlyList<AttributeAdminDto>>;
public sealed record SaveAttributeCommand(Guid? Id, AttributeInput Input, Guid Actor) : IRequest<Guid>;
public sealed record ArchiveAttributeCommand(Guid Id, Guid Actor) : IRequest;
public sealed record ListAttributeValuesQuery() : IRequest<IReadOnlyList<AttributeValueAdminDto>>;
public sealed record SaveAttributeValueCommand(Guid? Id, AttributeValueInput Input, Guid Actor) : IRequest<Guid>;
public sealed record ArchiveAttributeValueCommand(Guid Id, Guid Actor) : IRequest;
public sealed record ListCategoryAttributesQuery() : IRequest<IReadOnlyList<CategoryAttributeAdminDto>>;
public sealed record SaveCategoryAttributeCommand(Guid? Id, CategoryAttributeInput Input, Guid Actor) : IRequest<Guid>;
public sealed record ArchiveCategoryAttributeCommand(Guid Id, Guid Actor) : IRequest;
public sealed record EffectiveAttributesQuery(Guid CategoryId) : IRequest<IReadOnlyList<EffectiveAttributeDto>>;
public sealed record AdminProductsQuery(CatalogAdminSearch Search) : IRequest<PageResult<ProductAdminSummary>>;
public sealed record AdminProductQuery(Guid Id, bool IncludeCost) : IRequest<ProductAdminDto>;
public sealed record SaveProductCommand(Guid? Id, ProductInput Input, Guid Actor, bool CanChangeCost) : IRequest<Guid>;
public sealed record ArchiveProductCommand(Guid Id, Guid Actor) : IRequest;
public sealed record ImportProductsCommand(ProductImportRequest Input, Guid Actor, bool CanChangeCost) : IRequest<ProductImportResult>;
public sealed record BulkPriceCommand(BulkPriceRequest Input, Guid Actor) : IRequest<BulkPriceResult>;
public sealed record GenerateVariantsQuery(Guid CategoryId, GenerateVariantsRequest Input) : IRequest<IReadOnlyList<VariantCombinationDto>>;
public sealed record PublicProductQuery(string Slug) : IRequest<PublicProductDetail>;

public sealed class CatalogManagementHandlers(ICatalogManagement service) :
    IRequestHandler<ListCategoriesQuery, IReadOnlyList<CategoryAdminDto>>,
    IRequestHandler<SaveCategoryCommand, Guid>,
    IRequestHandler<ArchiveCategoryCommand>,
    IRequestHandler<ListBrandsQuery, IReadOnlyList<BrandAdminDto>>,
    IRequestHandler<SaveBrandCommand, Guid>,
    IRequestHandler<ArchiveBrandCommand>,
    IRequestHandler<ListAttributesQuery, IReadOnlyList<AttributeAdminDto>>,
    IRequestHandler<SaveAttributeCommand, Guid>,
    IRequestHandler<ArchiveAttributeCommand>,
    IRequestHandler<ListAttributeValuesQuery, IReadOnlyList<AttributeValueAdminDto>>,
    IRequestHandler<SaveAttributeValueCommand, Guid>,
    IRequestHandler<ArchiveAttributeValueCommand>,
    IRequestHandler<ListCategoryAttributesQuery, IReadOnlyList<CategoryAttributeAdminDto>>,
    IRequestHandler<SaveCategoryAttributeCommand, Guid>,
    IRequestHandler<ArchiveCategoryAttributeCommand>,
    IRequestHandler<EffectiveAttributesQuery, IReadOnlyList<EffectiveAttributeDto>>,
    IRequestHandler<AdminProductsQuery, PageResult<ProductAdminSummary>>,
    IRequestHandler<AdminProductQuery, ProductAdminDto>,
    IRequestHandler<SaveProductCommand, Guid>,
    IRequestHandler<ArchiveProductCommand>,
    IRequestHandler<ImportProductsCommand, ProductImportResult>,
    IRequestHandler<BulkPriceCommand, BulkPriceResult>,
    IRequestHandler<GenerateVariantsQuery, IReadOnlyList<VariantCombinationDto>>,
    IRequestHandler<PublicProductQuery, PublicProductDetail>
{
    public Task<IReadOnlyList<CategoryAdminDto>> Handle(ListCategoriesQuery x, CancellationToken ct) => service.ListCategoriesAsync(ct);
    public Task<Guid> Handle(SaveCategoryCommand x, CancellationToken ct) => service.SaveCategoryAsync(x.Id, x.Input, x.Actor, ct);
    public Task Handle(ArchiveCategoryCommand x, CancellationToken ct) => service.ArchiveCategoryAsync(x.Id, x.Actor, ct);
    public Task<IReadOnlyList<BrandAdminDto>> Handle(ListBrandsQuery x, CancellationToken ct) => service.ListBrandsAsync(ct);
    public Task<Guid> Handle(SaveBrandCommand x, CancellationToken ct) => service.SaveBrandAsync(x.Id, x.Input, x.Actor, ct);
    public Task Handle(ArchiveBrandCommand x, CancellationToken ct) => service.ArchiveBrandAsync(x.Id, x.Actor, ct);
    public Task<IReadOnlyList<AttributeAdminDto>> Handle(ListAttributesQuery x, CancellationToken ct) => service.ListAttributesAsync(ct);
    public Task<Guid> Handle(SaveAttributeCommand x, CancellationToken ct) => service.SaveAttributeAsync(x.Id, x.Input, x.Actor, ct);
    public Task Handle(ArchiveAttributeCommand x, CancellationToken ct) => service.ArchiveAttributeAsync(x.Id, x.Actor, ct);
    public Task<IReadOnlyList<AttributeValueAdminDto>> Handle(ListAttributeValuesQuery x, CancellationToken ct) => service.ListAttributeValuesAsync(ct);
    public Task<Guid> Handle(SaveAttributeValueCommand x, CancellationToken ct) => service.SaveAttributeValueAsync(x.Id, x.Input, x.Actor, ct);
    public Task Handle(ArchiveAttributeValueCommand x, CancellationToken ct) => service.ArchiveAttributeValueAsync(x.Id, x.Actor, ct);
    public Task<IReadOnlyList<CategoryAttributeAdminDto>> Handle(ListCategoryAttributesQuery x, CancellationToken ct) => service.ListCategoryAttributesAsync(ct);
    public Task<Guid> Handle(SaveCategoryAttributeCommand x, CancellationToken ct) => service.SaveCategoryAttributeAsync(x.Id, x.Input, x.Actor, ct);
    public Task Handle(ArchiveCategoryAttributeCommand x, CancellationToken ct) => service.ArchiveCategoryAttributeAsync(x.Id, x.Actor, ct);
    public Task<IReadOnlyList<EffectiveAttributeDto>> Handle(EffectiveAttributesQuery x, CancellationToken ct) => service.EffectiveAttributesAsync(x.CategoryId, ct);
    public Task<PageResult<ProductAdminSummary>> Handle(AdminProductsQuery x, CancellationToken ct) => service.ListProductsAsync(x.Search, ct);
    public Task<ProductAdminDto> Handle(AdminProductQuery x, CancellationToken ct) => service.GetProductAsync(x.Id, x.IncludeCost, ct);
    public Task<Guid> Handle(SaveProductCommand x, CancellationToken ct) => service.SaveProductAsync(x.Id, x.Input, x.Actor, x.CanChangeCost, ct);
    public Task Handle(ArchiveProductCommand x, CancellationToken ct) => service.ArchiveProductAsync(x.Id, x.Actor, ct);
    public Task<ProductImportResult> Handle(ImportProductsCommand x, CancellationToken ct) => service.ImportProductsAsync(x.Input, x.Actor, x.CanChangeCost, ct);
    public Task<BulkPriceResult> Handle(BulkPriceCommand x, CancellationToken ct) => service.UpdatePricesAsync(x.Input, x.Actor, ct);
    public Task<IReadOnlyList<VariantCombinationDto>> Handle(GenerateVariantsQuery x, CancellationToken ct) => service.GenerateVariantsAsync(x.CategoryId, x.Input, ct);
    public Task<PublicProductDetail> Handle(PublicProductQuery x, CancellationToken ct) => service.GetPublicProductAsync(x.Slug, ct);
}
