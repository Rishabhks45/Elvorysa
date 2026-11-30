using Elvorysa.Contracts;
using Elvorysa.WebServer.Models;
namespace Elvorysa.WebServer.Services.Account;
public sealed class AccountService(UiApi api,UiSession session):IAccountService
{
    private Task<CustomerAccountDto>? read;
    private long version=-1;
    public Task<CustomerAccountDto> GetAsync()
    {
        if(version==session.Version&&read is {IsCompleted:false})return read;
        version=session.Version;
        return read=api.Get<CustomerAccountDto>("customer/account");
    }
    public async Task<CustomerAccountDto> UpdateAsync(UpdateProfileRequest request)
    {
        var result=await api.Save<CustomerAccountDto>("PUT","customer/account",request);read=null;return result;
    }
    public async Task<CustomerAccountDto> RemoveAvatarAsync()
    {
        var result=await api.Send<CustomerAccountDto>("DELETE","backend/customer/account/avatar");read=null;return result;
    }
    public Task<AddressDto[]> GetAddressesAsync()=>api.Get<AddressDto[]>("customer/account/addresses");
    public Task<AddressDto[]> SaveAddressAsync(Guid? id,AddressInput input)=>api.Save<AddressDto[]>(id.HasValue?"PUT":"POST","customer/account/addresses"+(id.HasValue?"/"+id.Value:""),input);
    public Task<AddressDto[]> SetDefaultAddressAsync(Guid id)=>api.Save<AddressDto[]>("PUT","customer/account/addresses/"+id+"/default",new {});
    public Task<AddressDto[]> RemoveAddressAsync(Guid id)=>api.Send<AddressDto[]>("DELETE","backend/customer/account/addresses/"+id);
    public Task<CustomerRewardsDto> GetRewardsAsync()=>api.Get<CustomerRewardsDto>("customer/rewards");
    public Task<PageResult<RewardHistoryDto>> GetHistoryAsync(int page)=>api.Get<PageResult<RewardHistoryDto>>("customer/rewards/history"+UiApi.Query(("page",page.ToString())));
    public Task<CartReminderPreference> GetCartReminderAsync()=>api.Get<CartReminderPreference>("customer/cart-reminders");
    public Task<CartReminderPreference> SetCartReminderAsync(bool enabled)=>api.Save<CartReminderPreference>("PUT","customer/cart-reminders",new CartReminderPreference(enabled));
}
