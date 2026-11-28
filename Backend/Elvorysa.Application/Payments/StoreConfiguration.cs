using Elvorysa.Contracts;
using MediatR;
namespace Elvorysa.Application.Payments;
public interface IStoreConfiguration
{
    Task<IReadOnlyList<TaxRateDto>> Taxes(bool activeOnly,CancellationToken ct);
    Task<IReadOnlyList<ShippingMethodDto>> Shipping(CancellationToken ct);
    Task<TaxRateDto> SaveTax(Guid? id,TaxRateInput input,Guid actor,CancellationToken ct);
    Task<ShippingMethodDto> SaveShipping(Guid? id,ShippingMethodInput input,Guid actor,CancellationToken ct);
}
public sealed record ListTaxesQuery(bool ActiveOnly):IRequest<IReadOnlyList<TaxRateDto>>;
public sealed record ListShippingQuery():IRequest<IReadOnlyList<ShippingMethodDto>>;
public sealed record SaveTaxCommand(Guid? Id,TaxRateInput Input,Guid Actor):IRequest<TaxRateDto>;
public sealed record SaveShippingCommand(Guid? Id,ShippingMethodInput Input,Guid Actor):IRequest<ShippingMethodDto>;
public sealed class StoreConfigurationHandlers(IStoreConfiguration service):
    IRequestHandler<ListTaxesQuery,IReadOnlyList<TaxRateDto>>,IRequestHandler<ListShippingQuery,IReadOnlyList<ShippingMethodDto>>,
    IRequestHandler<SaveTaxCommand,TaxRateDto>,IRequestHandler<SaveShippingCommand,ShippingMethodDto>
{
    public Task<IReadOnlyList<TaxRateDto>> Handle(ListTaxesQuery x,CancellationToken ct)=>service.Taxes(x.ActiveOnly,ct);
    public Task<IReadOnlyList<ShippingMethodDto>> Handle(ListShippingQuery x,CancellationToken ct)=>service.Shipping(ct);
    public Task<TaxRateDto> Handle(SaveTaxCommand x,CancellationToken ct)=>service.SaveTax(x.Id,x.Input,x.Actor,ct);
    public Task<ShippingMethodDto> Handle(SaveShippingCommand x,CancellationToken ct)=>service.SaveShipping(x.Id,x.Input,x.Actor,ct);
}
