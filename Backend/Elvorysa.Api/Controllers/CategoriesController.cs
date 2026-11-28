using Elvorysa.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Elvorysa.Application.Catalog;
namespace Elvorysa.Api.Controllers;

[Route("api/v1/admin/catalog/categories")]
[Authorize(Policy = AuthPolicies.StaffOnly)]
public sealed class CategoriesController(ISender sender) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<CategoryAdminDto>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CategoryAdminDto>>>> GetAll(CancellationToken cancellationToken)
    {
        return ApiOk(await sender.Send(new ListCategoriesQuery(), cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType<ApiResponse<CatalogSaved>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<CatalogSaved>>> Create([FromBody] CategoryInput request, CancellationToken cancellationToken)
    {
        return ApiOk(new CatalogSaved(await sender.Send(new SaveCategoryCommand(null, request, Actor), cancellationToken)), "Category created successfully.");
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ApiResponse<CatalogSaved>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<CatalogSaved>>> Update(Guid id, [FromBody] CategoryInput request, CancellationToken cancellationToken)
    {
        return ApiOk(new CatalogSaved(await sender.Send(new SaveCategoryCommand(id, request, Actor), cancellationToken)), "Category updated successfully.");
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType<object>(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ArchiveCategoryCommand(id, Actor), cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/effective-attributes")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<EffectiveAttributeDto>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<EffectiveAttributeDto>>>> GetEffectiveAttributes(Guid id, CancellationToken cancellationToken)
    {
        return ApiOk(await sender.Send(new EffectiveAttributesQuery(id), cancellationToken));
    }

    [HttpPost("{id:guid}/generate-variants")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<VariantCombinationDto>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<VariantCombinationDto>>>> GenerateVariants(Guid id, [FromBody] GenerateVariantsRequest request, CancellationToken cancellationToken)
    {
        return ApiOk(await sender.Send(new GenerateVariantsQuery(id, request), cancellationToken));
    }

}
