using Elvorysa.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Elvorysa.Application.Catalog;
namespace Elvorysa.Api.Controllers;

[Route("api/v1/admin/catalog/products")]
[Authorize(Policy = AuthPolicies.StaffOnly)]
public sealed class ProductsController(ISender sender) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<PageResult<ProductAdminSummary>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PageResult<ProductAdminSummary>>>> GetAll([FromQuery] string? q, [FromQuery] Guid? brandId, [FromQuery] Guid? categoryId, [FromQuery] CatalogProductStatus? status, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken cancellationToken)
    {
        var search = new CatalogAdminSearch(q, brandId, categoryId, status, page ?? 1, pageSize ?? 24);
        await ValidateAsync(search, cancellationToken);
        return ApiOk(await sender.Send(new AdminProductsQuery(search), cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<ApiResponse<ProductAdminDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ProductAdminDto>>> GetById(Guid id, CancellationToken cancellationToken)
    {
        return ApiOk(await sender.Send(new AdminProductQuery(id, CanChangeCost), cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType<ApiResponse<CatalogSaved>>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<CatalogSaved>>> Create([FromBody] ProductInput request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(new SaveProductCommand(null, request, Actor, CanChangeCost), cancellationToken);
        return ApiCreated($"/api/v1/admin/catalog/products/{id:D}", new CatalogSaved(id), "Product created successfully.");
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ApiResponse<CatalogSaved>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<CatalogSaved>>> Update(Guid id, [FromBody] ProductInput request, CancellationToken cancellationToken)
    {
        return ApiOk(new CatalogSaved(await sender.Send(new SaveProductCommand(id, request, Actor, CanChangeCost), cancellationToken)), "Product updated successfully.");
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType<object>(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ArchiveProductCommand(id, Actor), cancellationToken);
        return NoContent();
    }

    [HttpPost("import")]
    [ProducesResponseType<ApiResponse<ProductImportResult>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ProductImportResult>>> Import([FromBody] ProductImportRequest request, CancellationToken cancellationToken)
    {
        return ApiOk(await sender.Send(new ImportProductsCommand(request, Actor, CanChangeCost), cancellationToken), "Products imported successfully.");
    }

    [HttpPost("bulk-prices")]
    [ProducesResponseType<ApiResponse<BulkPriceResult>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<BulkPriceResult>>> UpdatePrices([FromBody] BulkPriceRequest request, CancellationToken cancellationToken)
    {
        return ApiOk(await sender.Send(new BulkPriceCommand(request, Actor), cancellationToken), "Prices updated successfully.");
    }

}
