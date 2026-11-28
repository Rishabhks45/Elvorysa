using Elvorysa.Contracts;
using FluentValidation;
using MediatR;
namespace Elvorysa.Application.Catalog;
public interface ICatalogReader
{
    Task<IReadOnlyList<CategoryDto>> CategoriesAsync(CancellationToken ct);
    Task<IReadOnlyList<BrandDto>> BrandsAsync(CancellationToken ct);
    Task<PageResult<ProductDto>> ProductsAsync(ProductSearch search,CancellationToken ct);
}
public sealed record ListProductsQuery(ProductSearch Search):IRequest<PageResult<ProductDto>>;
public sealed class ProductSearchValidator:AbstractValidator<ProductSearch>
{
    public ProductSearchValidator()
    {
        RuleFor(x=>x.Page).InclusiveBetween(1,10000);
        RuleFor(x=>x.PageSize).InclusiveBetween(1,100);
        RuleFor(x=>x.Query).MaximumLength(200);
        RuleFor(x=>x.MinPrice).Must(x=>!x.HasValue || CatalogRules.Money(x.Value));
        RuleFor(x=>x.MaxPrice).Must(x=>!x.HasValue || CatalogRules.Money(x.Value));
        RuleFor(x=>x).Must(x=>!x.MinPrice.HasValue || !x.MaxPrice.HasValue || x.MinPrice.Value<=x.MaxPrice.Value).WithMessage("Minimum price cannot exceed maximum price.");
    }
}
public sealed class ListProductsHandler(ICatalogReader reader):IRequestHandler<ListProductsQuery,PageResult<ProductDto>>
{
    public Task<PageResult<ProductDto>> Handle(ListProductsQuery request,CancellationToken ct)=>reader.ProductsAsync(request.Search,ct);
}
