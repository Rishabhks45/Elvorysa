using Elvorysa.Application.Finance;
using Elvorysa.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Elvorysa.Api.Controllers;
[Authorize(Policy=AuthPolicies.AdminOnly)]
[Route("api/v1/admin/gst-invoices")]
public sealed class GstInvoicesController(ISender sender):ApiControllerBase
{
    [HttpPost("issue")]
    public async Task<ActionResult<ApiResponse<GstInvoiceDocument>>> Issue([FromBody]IssueGstInvoiceRequest input,CancellationToken ct)=>ApiOk(await sender.Send(new IssueGstInvoiceCommand(input.OrderId,Actor),ct));
    [HttpGet("{orderId:guid}")]
    public async Task<ActionResult<ApiResponse<GstInvoiceDocument>>> Get(Guid orderId,CancellationToken ct)=>ApiOk(await sender.Send(new GstInvoiceQuery(orderId,null),ct));
    [HttpGet("{orderId:guid}/pdf")]
    public async Task<ActionResult<ApiResponse<GstInvoicePdf>>> Pdf(Guid orderId,CancellationToken ct)=>ApiOk(await sender.Send(new GstInvoicePdfQuery(orderId,null),ct));
    [HttpGet("{orderId:guid}/credits")]
    public async Task<ActionResult<ApiResponse<GstCreditPreview[]>>> Credits(Guid orderId,CancellationToken ct)=>ApiOk(await sender.Send(new GstCreditPreviewsQuery(orderId),ct));
}
[Authorize(Policy=AuthPolicies.CustomerOnly)]
[Route("api/v1/customer/gst-invoices")]
public sealed class CustomerGstInvoicesController(ISender sender):ApiControllerBase
{
    [HttpGet("{orderId:guid}")]
    public async Task<ActionResult<ApiResponse<GstInvoiceDocument>>> Get(Guid orderId,CancellationToken ct)=>ApiOk(await sender.Send(new GstInvoiceQuery(orderId,Actor),ct));
    [HttpGet("{orderId:guid}/pdf")]
    public async Task<ActionResult<ApiResponse<GstInvoicePdf>>> Pdf(Guid orderId,CancellationToken ct)=>ApiOk(await sender.Send(new GstInvoicePdfQuery(orderId,Actor),ct));
}
