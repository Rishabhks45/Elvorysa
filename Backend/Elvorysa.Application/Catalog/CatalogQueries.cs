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
    }
}
public sealed class ListProductsHandler(ICatalogReader reader):IRequestHandler<ListProductsQuery,PageResult<ProductDto>>
{
    public Task<PageResult<ProductDto>> Handle(ListProductsQuery request,CancellationToken ct)=>reader.ProductsAsync(request.Search,ct);
}
