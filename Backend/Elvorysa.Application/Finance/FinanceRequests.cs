using Elvorysa.Contracts;
using FluentValidation;
using MediatR;

namespace Elvorysa.Application.Finance;
public interface IFinanceReader
{
    Task<FinanceOverview> Overview(FinanceSearch s,CancellationToken ct);
    Task<PageResult<FinanceSale>> Sales(FinanceSearch s,CancellationToken ct);
    Task<PageResult<FinanceProduct>> Products(FinanceSearch s,CancellationToken ct);
    Task<PageResult<FinanceCustomer>> Customers(FinanceSearch s,CancellationToken ct);
    Task<PageResult<FinanceInvoice>> Invoices(FinanceSearch s,CancellationToken ct);
    Task<FinanceInvoicePreview> Preview(Guid orderId,PaymentGatewayMode mode,CancellationToken ct);
}
public sealed record FinanceOverviewQuery(FinanceSearch Search):IRequest<FinanceOverview>;
public sealed record FinanceSalesQuery(FinanceSearch Search):IRequest<PageResult<FinanceSale>>;
public sealed record FinanceProductsQuery(FinanceSearch Search):IRequest<PageResult<FinanceProduct>>;
public sealed record FinanceCustomersQuery(FinanceSearch Search):IRequest<PageResult<FinanceCustomer>>;
public sealed record FinanceInvoicesQuery(FinanceSearch Search):IRequest<PageResult<FinanceInvoice>>;
public sealed record FinanceInvoicePreviewQuery(Guid OrderId,PaymentGatewayMode Mode):IRequest<FinanceInvoicePreview>;
public sealed class FinanceHandlers(IFinanceReader r):
    IRequestHandler<FinanceOverviewQuery,FinanceOverview>,
    IRequestHandler<FinanceSalesQuery,PageResult<FinanceSale>>,
    IRequestHandler<FinanceProductsQuery,PageResult<FinanceProduct>>,
    IRequestHandler<FinanceCustomersQuery,PageResult<FinanceCustomer>>,
    IRequestHandler<FinanceInvoicesQuery,PageResult<FinanceInvoice>>,
    IRequestHandler<FinanceInvoicePreviewQuery,FinanceInvoicePreview>
{
    public Task<FinanceOverview> Handle(FinanceOverviewQuery q,CancellationToken ct)=>r.Overview(q.Search,ct);
    public Task<PageResult<FinanceSale>> Handle(FinanceSalesQuery q,CancellationToken ct)=>r.Sales(q.Search,ct);
    public Task<PageResult<FinanceProduct>> Handle(FinanceProductsQuery q,CancellationToken ct)=>r.Products(q.Search,ct);
    public Task<PageResult<FinanceCustomer>> Handle(FinanceCustomersQuery q,CancellationToken ct)=>r.Customers(q.Search,ct);
    public Task<PageResult<FinanceInvoice>> Handle(FinanceInvoicesQuery q,CancellationToken ct)=>r.Invoices(q.Search,ct);
    public Task<FinanceInvoicePreview> Handle(FinanceInvoicePreviewQuery q,CancellationToken ct)=>r.Preview(q.OrderId,q.Mode,ct);
}
public sealed class FinanceSearchValidator:AbstractValidator<FinanceSearch>
{
    public FinanceSearchValidator()
    {
        RuleFor(x=>x).Must(x=>x.From.Year>=2000&&x.To.Year<=2099&&x.To.DayNumber-x.From.DayNumber is >=0 and <=366).WithMessage("Select a valid date range of at most 367 days.");
        RuleFor(x=>x.Mode).IsInEnum();
        RuleFor(x=>x.Page).InclusiveBetween(1,10000);
        RuleFor(x=>x.PageSize).InclusiveBetween(1,100);
        RuleFor(x=>x.Query).MaximumLength(200);
    }
}
public static class FinanceDates
{
    private static readonly TimeSpan IndiaOffset=TimeSpan.FromMinutes(330);
    public static DateTimeOffset Start(DateOnly date)=>new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue),IndiaOffset).ToUniversalTime();
    public static DateOnly IndiaDate(DateTimeOffset instant)=>DateOnly.FromDateTime(instant.ToOffset(IndiaOffset).DateTime);
}
