using Elvorysa.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Elvorysa.Application.Catalog;
namespace Elvorysa.Api.Controllers;

[Route("api/v1/admin/catalog/attributes")]
[Authorize(Policy = AuthPolicies.StaffOnly)]
public sealed class AttributesController(ISender sender) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<AttributeAdminDto>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AttributeAdminDto>>>> GetAll(CancellationToken cancellationToken)
    {
        return ApiOk(await sender.Send(new ListAttributesQuery(), cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType<ApiResponse<CatalogSaved>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<CatalogSaved>>> Create([FromBody] AttributeInput request, CancellationToken cancellationToken)
    {
        return ApiOk(new CatalogSaved(await sender.Send(new SaveAttributeCommand(null, request, Actor), cancellationToken)), "Attribute created successfully.");
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ApiResponse<CatalogSaved>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<CatalogSaved>>> Update(Guid id, [FromBody] AttributeInput request, CancellationToken cancellationToken)
    {
        return ApiOk(new CatalogSaved(await sender.Send(new SaveAttributeCommand(id, request, Actor), cancellationToken)), "Attribute updated successfully.");
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType<object>(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ArchiveAttributeCommand(id, Actor), cancellationToken);
        return NoContent();
    }

}
