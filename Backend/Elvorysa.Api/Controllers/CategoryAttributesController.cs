using Elvorysa.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Elvorysa.Application.Catalog;
namespace Elvorysa.Api.Controllers;

[Route("api/v1/admin/catalog/category-attributes")]
[Authorize(Policy = AuthPolicies.StaffOnly)]
public sealed class CategoryAttributesController(ISender sender) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<CategoryAttributeAdminDto>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CategoryAttributeAdminDto>>>> GetAll(CancellationToken cancellationToken)
    {
        return ApiOk(await sender.Send(new ListCategoryAttributesQuery(), cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType<ApiResponse<CatalogSaved>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<CatalogSaved>>> Create([FromBody] CategoryAttributeInput request, CancellationToken cancellationToken)
    {
        return ApiOk(new CatalogSaved(await sender.Send(new SaveCategoryAttributeCommand(null, request, Actor), cancellationToken)), "CategoryAttribute created successfully.");
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ApiResponse<CatalogSaved>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<CatalogSaved>>> Update(Guid id, [FromBody] CategoryAttributeInput request, CancellationToken cancellationToken)
    {
        return ApiOk(new CatalogSaved(await sender.Send(new SaveCategoryAttributeCommand(id, request, Actor), cancellationToken)), "CategoryAttribute updated successfully.");
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType<object>(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ArchiveCategoryAttributeCommand(id, Actor), cancellationToken);
        return NoContent();
    }

}
