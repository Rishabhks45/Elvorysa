using Elvorysa.Contracts;
using Elvorysa.WebServer.Models;
namespace Elvorysa.WebServer.Services.Notifications;
public interface IStaffNotificationService
{
    Task<StaffOrderNotificationDto[]> GetAsync();
    Task<InventorySummaryDto> GetInventorySummaryAsync();
}
public sealed class StaffNotificationService(UiApi api):IStaffNotificationService
{
    public Task<StaffOrderNotificationDto[]> GetAsync()=>api.Get<StaffOrderNotificationDto[]>("admin/fulfillment/notifications");
    public Task<InventorySummaryDto> GetInventorySummaryAsync()=>api.Get<InventorySummaryDto>("admin/inventory/summary");
}
