using Elvorysa.Contracts;
using MediatR;
namespace Elvorysa.Application.Payments;

public interface ICheckoutService
{
    Task<CheckoutAvailability> Availability(CancellationToken ct);
    Task<CheckoutQuote> Quote(Guid actor,CheckoutQuoteRequest request,CancellationToken ct);
    Task<CheckoutOrderDto> Place(Guid actor,PlaceCheckoutOrderRequest request,CancellationToken ct);
    Task<CheckoutOrderDto> Get(Guid actor,Guid id,CancellationToken ct);
    Task<PageResult<CheckoutOrderDto>> List(Guid actor,int page,CancellationToken ct,string? group = null);
}
public sealed record CheckoutAvailabilityQuery() : IRequest<CheckoutAvailability>;
public sealed record CheckoutQuoteQuery(Guid Actor,CheckoutQuoteRequest Request) : IRequest<CheckoutQuote>;
public sealed record PlaceCheckoutOrderCommand(Guid Actor,PlaceCheckoutOrderRequest Request) : IRequest<CheckoutOrderDto>;
public sealed record CheckoutOrderQuery(Guid Actor,Guid Id) : IRequest<CheckoutOrderDto>;
public sealed record CheckoutOrdersQuery(Guid Actor,int Page,string? Group = null) : IRequest<PageResult<CheckoutOrderDto>>;
public sealed class CheckoutHandlers(ICheckoutService service) :
    IRequestHandler<CheckoutAvailabilityQuery,CheckoutAvailability>, IRequestHandler<CheckoutQuoteQuery,CheckoutQuote>,
    IRequestHandler<PlaceCheckoutOrderCommand,CheckoutOrderDto>, IRequestHandler<CheckoutOrderQuery,CheckoutOrderDto>,
    IRequestHandler<CheckoutOrdersQuery,PageResult<CheckoutOrderDto>>
{
    public Task<CheckoutAvailability> Handle(CheckoutAvailabilityQuery x,CancellationToken ct)=>service.Availability(ct);
    public Task<CheckoutQuote> Handle(CheckoutQuoteQuery x,CancellationToken ct)=>service.Quote(x.Actor,x.Request,ct);
    public Task<CheckoutOrderDto> Handle(PlaceCheckoutOrderCommand x,CancellationToken ct)=>service.Place(x.Actor,x.Request,ct);
    public Task<CheckoutOrderDto> Handle(CheckoutOrderQuery x,CancellationToken ct)=>service.Get(x.Actor,x.Id,ct);
    public Task<PageResult<CheckoutOrderDto>> Handle(CheckoutOrdersQuery x,CancellationToken ct)=>service.List(x.Actor,x.Page,ct,x.Group);
}
