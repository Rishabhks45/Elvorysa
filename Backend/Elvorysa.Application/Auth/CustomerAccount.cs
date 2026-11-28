using Elvorysa.Contracts;
namespace Elvorysa.Application.Auth;
public interface ICustomerAccount
{
    Task<UserProfileDto> Profile(Guid actor,CancellationToken ct);
    Task<UserProfileDto> Update(Guid actor,UpdateProfileRequest input,CancellationToken ct);
    Task<IReadOnlyList<AddressDto>> Addresses(Guid actor,CancellationToken ct);
    Task<IReadOnlyList<AddressDto>> SaveAddress(Guid actor,Guid? id,AddressInput input,CancellationToken ct);
    Task<IReadOnlyList<AddressDto>> RemoveAddress(Guid actor,Guid id,CancellationToken ct);
    Task<IReadOnlyList<AddressDto>> DefaultAddress(Guid actor,Guid id,CancellationToken ct);
}
