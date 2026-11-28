using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace Elvorysa.Api.Controllers;
[Route("api/v1/admin/store-configuration")]
[Authorize(Policy=AuthPolicies.AdminOnly)]
public sealed class StoreConfigurationController(ISender sender):ApiControllerBase
{
    [HttpGet("tax-rates")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<TaxRateDto>>>(200)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TaxRateDto>>>> Taxes(CancellationToken ct)=>ApiOk(await sender.Send(new ListTaxesQuery(false),ct));
    [HttpPost("tax-rates")]
    [ProducesResponseType<ApiResponse<TaxRateDto>>(200)]
    public async Task<ActionResult<ApiResponse<TaxRateDto>>> AddTax([FromBody]TaxRateInput input,CancellationToken ct)=>ApiOk(await sender.Send(new SaveTaxCommand(null,input,Actor),ct));
    [HttpPut("tax-rates/{id:guid}")]
    [ProducesResponseType<ApiResponse<TaxRateDto>>(200)]
    public async Task<ActionResult<ApiResponse<TaxRateDto>>> EditTax(Guid id,[FromBody]TaxRateInput input,CancellationToken ct)=>ApiOk(await sender.Send(new SaveTaxCommand(id,input,Actor),ct));
    [HttpGet("shipping-methods")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<ShippingMethodDto>>>(200)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ShippingMethodDto>>>> Shipping(CancellationToken ct)=>ApiOk(await sender.Send(new ListShippingQuery(),ct));
    [HttpPost("shipping-methods")]
    [ProducesResponseType<ApiResponse<ShippingMethodDto>>(200)]
    public async Task<ActionResult<ApiResponse<ShippingMethodDto>>> AddShipping([FromBody]ShippingMethodInput input,CancellationToken ct)=>ApiOk(await sender.Send(new SaveShippingCommand(null,input,Actor),ct));
    [HttpPut("shipping-methods/{id:guid}")]
    [ProducesResponseType<ApiResponse<ShippingMethodDto>>(200)]
    public async Task<ActionResult<ApiResponse<ShippingMethodDto>>> EditShipping(Guid id,[FromBody]ShippingMethodInput input,CancellationToken ct)=>ApiOk(await sender.Send(new SaveShippingCommand(id,input,Actor),ct));
}
[Route("api/v1/admin/catalog/tax-rates")]
[Authorize(Policy=AuthPolicies.StaffOnly)]
public sealed class CatalogTaxController(ISender sender):ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<TaxRateDto>>>(200)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TaxRateDto>>>> Get(CancellationToken ct)=>ApiOk(await sender.Send(new ListTaxesQuery(false),ct));
}
