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
    [HttpGet("{orderId:guid}/test-receipt")]
    public async Task<ActionResult<ApiResponse<GstInvoicePdf>>> TestReceipt(Guid orderId,CancellationToken ct)=>ApiOk(await sender.Send(new TestPaymentReceiptQuery(orderId,null),ct));
    [HttpGet("{orderId:guid}/pdf")]
    public async Task<ActionResult<ApiResponse<GstInvoicePdf>>> Pdf(Guid orderId,CancellationToken ct)=>ApiOk(await sender.Send(new GstInvoicePdfQuery(orderId,null),ct));
    [HttpPost("{orderId:guid}/credits/{refundId:guid}")]
    public async Task<ActionResult<ApiResponse<GstInvoiceDocument>>> IssueCredit(Guid orderId,Guid refundId,CancellationToken ct)=>ApiOk(await sender.Send(new IssueGstCreditCommand(orderId,refundId,Actor),ct));
    [HttpGet("{orderId:guid}/credits/{refundId:guid}/pdf")]
    public async Task<ActionResult<ApiResponse<GstInvoicePdf>>> CreditPdf(Guid orderId,Guid refundId,CancellationToken ct)=>ApiOk(await sender.Send(new GstCreditPdfQuery(orderId,refundId,null),ct));
    [HttpGet("{orderId:guid}/credits")]
    public async Task<ActionResult<ApiResponse<GstCreditPreview[]>>> Credits(Guid orderId,CancellationToken ct)=>ApiOk(await sender.Send(new GstCreditPreviewsQuery(orderId),ct));
}
[Authorize(Policy=AuthPolicies.CustomerOnly)]
[Route("api/v1/customer/gst-invoices")]
public sealed class CustomerGstInvoicesController(ISender sender):ApiControllerBase
{
    [HttpGet("{orderId:guid}/credits")]
    public async Task<ActionResult<ApiResponse<GstInvoiceDocument[]>>> Credits(Guid orderId,CancellationToken ct)=>ApiOk(await sender.Send(new GstIssuedCreditsQuery(orderId,Actor),ct));
    [HttpGet("{orderId:guid}/credits/{refundId:guid}/pdf")]
    public async Task<ActionResult<ApiResponse<GstInvoicePdf>>> CreditPdf(Guid orderId,Guid refundId,CancellationToken ct)=>ApiOk(await sender.Send(new GstCreditPdfQuery(orderId,refundId,Actor),ct));
    [HttpGet("{orderId:guid}")]
    public async Task<ActionResult<ApiResponse<GstInvoiceDocument>>> Get(Guid orderId,CancellationToken ct)=>ApiOk(await sender.Send(new GstInvoiceQuery(orderId,Actor),ct));
    [HttpGet("{orderId:guid}/test-receipt")]
    public async Task<ActionResult<ApiResponse<GstInvoicePdf>>> TestReceipt(Guid orderId,CancellationToken ct)=>ApiOk(await sender.Send(new TestPaymentReceiptQuery(orderId,Actor),ct));
    [HttpGet("{orderId:guid}/pdf")]
    public async Task<ActionResult<ApiResponse<GstInvoicePdf>>> Pdf(Guid orderId,CancellationToken ct)=>ApiOk(await sender.Send(new GstInvoicePdfQuery(orderId,Actor),ct));
}
