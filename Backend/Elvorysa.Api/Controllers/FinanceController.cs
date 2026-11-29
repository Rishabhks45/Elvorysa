using Elvorysa.Application.Finance;
using Elvorysa.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Elvorysa.Api.Controllers;
[Authorize(Policy=AuthPolicies.AdminOnly)]
[Route("api/v1/admin/finance")]
public sealed class FinanceController(ISender sender,TimeProvider clock):ApiControllerBase
{
    private async Task<FinanceSearch> Search(DateOnly? from,DateOnly? to,PaymentGatewayMode mode,int page,int pageSize,string? q,CancellationToken ct)
    {
        var today=FinanceDates.IndiaDate(clock.GetUtcNow());
        var s=new FinanceSearch(from??new DateOnly(today.Year,today.Month,1),to??today,mode,page,pageSize,q);
        await ValidateAsync(s,ct);return s;
    }
    [HttpGet("overview")]
    public async Task<ActionResult<ApiResponse<FinanceOverview>>> Overview(DateOnly? from,DateOnly? to,PaymentGatewayMode mode=PaymentGatewayMode.Live,CancellationToken ct=default)=>ApiOk(await sender.Send(new FinanceOverviewQuery(await Search(from,to,mode,1,24,null,ct)),ct));
    [HttpGet("sales")]
    public async Task<ActionResult<ApiResponse<PageResult<FinanceSale>>>> Sales(DateOnly? from,DateOnly? to,PaymentGatewayMode mode=PaymentGatewayMode.Live,int page=1,int pageSize=24,string? q=null,CancellationToken ct=default)=>ApiOk(await sender.Send(new FinanceSalesQuery(await Search(from,to,mode,page,pageSize,q,ct)),ct));
    [HttpGet("products")]
    public async Task<ActionResult<ApiResponse<PageResult<FinanceProduct>>>> Products(DateOnly? from,DateOnly? to,PaymentGatewayMode mode=PaymentGatewayMode.Live,int page=1,int pageSize=24,string? q=null,CancellationToken ct=default)=>ApiOk(await sender.Send(new FinanceProductsQuery(await Search(from,to,mode,page,pageSize,q,ct)),ct));
    [HttpGet("customers")]
    public async Task<ActionResult<ApiResponse<PageResult<FinanceCustomer>>>> Customers(DateOnly? from,DateOnly? to,PaymentGatewayMode mode=PaymentGatewayMode.Live,int page=1,int pageSize=24,string? q=null,CancellationToken ct=default)=>ApiOk(await sender.Send(new FinanceCustomersQuery(await Search(from,to,mode,page,pageSize,q,ct)),ct));
    [HttpGet("invoices")]
    public async Task<ActionResult<ApiResponse<PageResult<FinanceInvoice>>>> Invoices(DateOnly? from,DateOnly? to,PaymentGatewayMode mode=PaymentGatewayMode.Live,int page=1,int pageSize=24,string? q=null,CancellationToken ct=default)=>ApiOk(await sender.Send(new FinanceInvoicesQuery(await Search(from,to,mode,page,pageSize,q,ct)),ct));
    [HttpGet("invoices/preview/{orderId:guid}")]
    public async Task<ActionResult<ApiResponse<FinanceInvoicePreview>>> Preview(Guid orderId,PaymentGatewayMode mode=PaymentGatewayMode.Live,CancellationToken ct=default)=>ApiOk(await sender.Send(new FinanceInvoicePreviewQuery(orderId,mode),ct));
}
