using Elvorysa.Contracts;
namespace Elvorysa.WebServer.Services.Account;
public interface IAccountService
{
    Task<CustomerAccountDto> GetAsync();
    Task<CustomerAccountDto> UpdateAsync(UpdateProfileRequest request);
    Task<CustomerAccountDto> RemoveAvatarAsync();
    Task<AddressDto[]> GetAddressesAsync();
    Task<AddressDto[]> SaveAddressAsync(Guid? id,AddressInput input);
    Task<AddressDto[]> SetDefaultAddressAsync(Guid id);
    Task<AddressDto[]> RemoveAddressAsync(Guid id);
    Task<CustomerRewardsDto> GetRewardsAsync();
    Task<PageResult<RewardHistoryDto>> GetHistoryAsync(int page);
    Task<CartReminderPreference> GetCartReminderAsync();
    Task<CartReminderPreference> SetCartReminderAsync(bool enabled);
}
