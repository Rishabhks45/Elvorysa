using Elvorysa.Contracts;
namespace Elvorysa.WebServer.Services.Orders;
public interface IOrderService
{
    Task<PageResult<CheckoutOrderDto>> ListAsync(int page, string? group = null);
    Task<CheckoutOrderDto> GetAsync(Guid id);
    Task<StaffOrderDetailDto> GetStaffDetailsAsync(Guid id);
    Task<bool> CancelAsync(Guid id);
    Task<bool> WithdrawCancellationAsync(Guid id);
    Task<CheckoutAvailability> GetAvailabilityAsync();
    Task<CheckoutQuote> QuoteAsync(CheckoutQuoteRequest request);
    Task<CheckoutOrderDto> PlaceAsync(PlaceCheckoutOrderRequest request);
    Task<PageResult<ReturnRecordDto>> ListReturnsAsync(int page);
    Task<ReturnableItemDto[]> GetReturnableAsync(Guid id);
    Task<ReturnRecordDto> RequestReturnAsync(RequestReturnInput request);
}
