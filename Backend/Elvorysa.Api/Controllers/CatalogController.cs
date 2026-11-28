using Elvorysa.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Elvorysa.Application.Catalog;
namespace Elvorysa.Api.Controllers;

[Route("api/v1")]
[AllowAnonymous]
public sealed class CatalogController(ISender sender, ICatalogReader reader) : ApiControllerBase
{
    [HttpGet("categories")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<CategoryDto>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CategoryDto>>>> Categories(CancellationToken cancellationToken)
    {
        return ApiOk(await reader.CategoriesAsync(cancellationToken));
    }

    [HttpGet("brands")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<BrandDto>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BrandDto>>>> Brands(CancellationToken cancellationToken)
    {
        return ApiOk(await reader.BrandsAsync(cancellationToken));
    }

    [HttpGet("catalog-filters")]
    public async Task<ActionResult<ApiResponse<CatalogFilterMetadata>>> Filters([FromQuery] Guid? categoryId,CancellationToken cancellationToken)=>ApiOk(await reader.FiltersAsync(categoryId,cancellationToken));

    [HttpGet("products")]
    [ProducesResponseType<ApiResponse<PageResult<ProductDto>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PageResult<ProductDto>>>> Products([FromQuery] string? q, [FromQuery] int? page, [FromQuery] int? pageSize, [FromQuery] Guid? brandId, [FromQuery] Guid? categoryId, [FromQuery] decimal? minPrice, [FromQuery] decimal? maxPrice, [FromQuery] string? sort, [FromQuery] string[]? filters, CancellationToken cancellationToken)
    {
        var search = new ProductSearch(q, page ?? 1, pageSize ?? 24, brandId, categoryId, minPrice, maxPrice,sort,filters);
        await ValidateAsync(search, cancellationToken);
        return ApiOk(await sender.Send(new ListProductsQuery(search), cancellationToken));
    }

    [HttpGet("products/{slug}")]
    [ProducesResponseType<ApiResponse<PublicProductDetail>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PublicProductDetail>>> Product(string slug, CancellationToken cancellationToken)
    {
        return ApiOk(await sender.Send(new PublicProductQuery(slug), cancellationToken));
    }

}
