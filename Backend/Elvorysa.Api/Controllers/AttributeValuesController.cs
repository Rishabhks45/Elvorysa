using Elvorysa.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Elvorysa.Application.Catalog;
namespace Elvorysa.Api.Controllers;

[Route("api/v1/admin/catalog/attribute-values")]
[Authorize(Policy = AuthPolicies.StaffOnly)]
public sealed class AttributeValuesController(ISender sender) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<AttributeValueAdminDto>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AttributeValueAdminDto>>>> GetAll(CancellationToken cancellationToken)
    {
        return ApiOk(await sender.Send(new ListAttributeValuesQuery(), cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType<ApiResponse<CatalogSaved>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<CatalogSaved>>> Create([FromBody] AttributeValueInput request, CancellationToken cancellationToken)
    {
        return ApiOk(new CatalogSaved(await sender.Send(new SaveAttributeValueCommand(null, request, Actor), cancellationToken)), "AttributeValue created successfully.");
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ApiResponse<CatalogSaved>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<CatalogSaved>>> Update(Guid id, [FromBody] AttributeValueInput request, CancellationToken cancellationToken)
    {
        return ApiOk(new CatalogSaved(await sender.Send(new SaveAttributeValueCommand(id, request, Actor), cancellationToken)), "AttributeValue updated successfully.");
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType<object>(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new ArchiveAttributeValueCommand(id, Actor), cancellationToken);
        return NoContent();
    }

}
