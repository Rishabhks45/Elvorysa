using Elvorysa.Contracts;
using Elvorysa.WebServer.Models;
namespace Elvorysa.WebServer.Services.Orders;
public sealed class OrderService(UiApi api):IOrderService
{
    public Task<PageResult<CheckoutOrderDto>> ListAsync(int page, string? group = null)=>api.Get<PageResult<CheckoutOrderDto>>("checkout/orders"+UiApi.Query(("page", page.ToString()), ("group", group)));
    public Task<CheckoutOrderDto> GetAsync(Guid id)=>api.Get<CheckoutOrderDto>("checkout/orders/"+id);
    public Task<StaffOrderDetailDto> GetStaffDetailsAsync(Guid id)=>api.Get<StaffOrderDetailDto>("admin/fulfillment/orders/"+id);
    public Task<bool> CancelAsync(Guid id)=>api.Save<bool>("POST","checkout/orders/"+id+"/cancel",new {});
    public Task<bool> WithdrawCancellationAsync(Guid id)=>api.Save<bool>("POST","checkout/orders/"+id+"/withdraw-cancellation",new {});
    public Task<CheckoutAvailability> GetAvailabilityAsync()=>api.Get<CheckoutAvailability>("checkout/availability");
    public Task<CheckoutQuote> QuoteAsync(CheckoutQuoteRequest request)=>api.Save<CheckoutQuote>("POST","checkout/quote",request);
    public Task<CheckoutOrderDto> PlaceAsync(PlaceCheckoutOrderRequest request)=>api.Save<CheckoutOrderDto>("POST","checkout/orders",request);
    public Task<PageResult<ReturnRecordDto>> ListReturnsAsync(int page)=>api.Get<PageResult<ReturnRecordDto>>("customer/returns?page="+page);
    public Task<ReturnableItemDto[]> GetReturnableAsync(Guid id)=>api.Get<ReturnableItemDto[]>("customer/returns/orders/"+id);
    public Task<ReturnRecordDto> RequestReturnAsync(RequestReturnInput request)=>api.Save<ReturnRecordDto>("POST","customer/returns",request);
}
