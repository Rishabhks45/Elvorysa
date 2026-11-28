using Elvorysa.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Elvorysa.Application.Inventory;
namespace Elvorysa.Api.Controllers;

[Route("api/v1/admin/inventory")]
[Authorize(Policy = AuthPolicies.StaffOnly)]
public sealed class InventoryController(ISender sender) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<PageResult<InventoryItemDto>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PageResult<InventoryItemDto>>>> GetAll([FromQuery] string? q, [FromQuery] Guid? brandId, [FromQuery] Guid? productId, [FromQuery] bool? lowStockOnly, [FromQuery] bool? isActive, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken cancellationToken)
    {
        var search = new InventorySearch(q, brandId, productId, lowStockOnly ?? false, isActive, page ?? 1, pageSize ?? 24);
        await ValidateAsync(search, cancellationToken);
        return ApiOk(await sender.Send(new ListInventoryQuery(search), cancellationToken));
    }

    [HttpGet("low-stock")]
    [ProducesResponseType<ApiResponse<PageResult<InventoryItemDto>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PageResult<InventoryItemDto>>>> LowStock([FromQuery] string? q, [FromQuery] Guid? brandId, [FromQuery] Guid? productId, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken cancellationToken)
    {
        var search = new InventorySearch(q, brandId, productId, true, true, page ?? 1, pageSize ?? 24);
        await ValidateAsync(search, cancellationToken);
        return ApiOk(await sender.Send(new ListInventoryQuery(search), cancellationToken));
    }

    [HttpGet("summary")]
    [ProducesResponseType<ApiResponse<InventorySummaryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<InventorySummaryDto>>> Summary(CancellationToken cancellationToken)
    {
        return ApiOk(await sender.Send(new InventorySummaryQuery(), cancellationToken));
    }

    [HttpGet("reports/valuation")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    [ProducesResponseType<ApiResponse<InventoryReportDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<InventoryReportDto>>> Valuation(CancellationToken cancellationToken)
    {
        return ApiOk(await sender.Send(new InventoryReportQuery(), cancellationToken));
    }

    [HttpGet("transactions")]
    [ProducesResponseType<ApiResponse<PageResult<StockMovementDto>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PageResult<StockMovementDto>>>> Transactions([FromQuery] Guid? variantId, [FromQuery] StockMovementType? type, [FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken cancellationToken)
    {
        var search = new StockHistorySearch(variantId, type, from, to, page ?? 1, pageSize ?? 50);
        await ValidateAsync(search, cancellationToken);
        return ApiOk(await sender.Send(new StockHistoryQuery(search), cancellationToken));
    }

    [HttpGet("{variantId:guid}")]
    [ProducesResponseType<ApiResponse<InventoryItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<InventoryItemDto>>> GetById(Guid variantId, CancellationToken cancellationToken)
    {
        return ApiOk(await sender.Send(new GetInventoryQuery(variantId), cancellationToken));
    }

    [HttpPost("{variantId:guid}/adjustments")]
    [ProducesResponseType<ApiResponse<StockMovementDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<StockMovementDto>>> Adjust(Guid variantId, [FromBody] StockAdjustmentRequest request, CancellationToken cancellationToken)
    {
        await ValidateAsync(request, cancellationToken);
        return ApiOk(await sender.Send(new AdjustStockCommand(variantId, request, Actor), cancellationToken), "Stock adjusted successfully.");
    }

    [HttpPut("{variantId:guid}/threshold")]
    [ProducesResponseType<object>(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetThreshold(Guid variantId, [FromBody] StockThresholdRequest request, CancellationToken cancellationToken)
    {
        await ValidateAsync(request, cancellationToken);
        await sender.Send(new SetStockThresholdCommand(variantId, request, Actor), cancellationToken);
        return NoContent();
    }

}
