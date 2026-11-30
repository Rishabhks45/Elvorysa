using Elvorysa.Contracts;
using Elvorysa.WebServer.Models;
namespace Elvorysa.WebServer.Services.Account;
public interface IStaffProfileService
{
    Task<UserProfileDto> UpdateAsync(UpdateProfileRequest input);
}
public sealed class StaffProfileService(UiApi api):IStaffProfileService
{
    public Task<UserProfileDto> UpdateAsync(UpdateProfileRequest input)=>api.Save<UserProfileDto>("PUT","admin/auth/me",input);
}
