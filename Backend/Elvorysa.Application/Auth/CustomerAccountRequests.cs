using Elvorysa.Contracts;
using MediatR;

namespace Elvorysa.Application.Auth;

public interface ICustomerAvatarStore
{
    bool Exists(Guid actor);
    Task<byte[]?> Read(Guid actor, CancellationToken ct);
    Task Save(Guid actor, byte[]? png, CancellationToken ct);
    void Remove(Guid actor);
}

public sealed record GetCustomerAccountQuery(Guid Actor) : IRequest<CustomerAccountDto>;
public sealed record UpdateCustomerProfileCommand(Guid Actor, UpdateProfileRequest Profile) : IRequest<CustomerAccountDto>;
public sealed record GetCustomerAvatarQuery(Guid Actor) : IRequest<byte[]?>;
public sealed record SaveCustomerAvatarCommand(Guid Actor, byte[] Png) : IRequest<CustomerAccountDto>;
public sealed record RemoveCustomerAvatarCommand(Guid Actor) : IRequest<CustomerAccountDto>;
public sealed record ListCustomerAddressesQuery(Guid Actor) : IRequest<IReadOnlyList<AddressDto>>;
public sealed record SaveCustomerAddressCommand(Guid Actor, Guid? AddressId, AddressInput Address) : IRequest<IReadOnlyList<AddressDto>>;
public sealed record RemoveCustomerAddressCommand(Guid Actor, Guid AddressId) : IRequest<IReadOnlyList<AddressDto>>;
public sealed record SetDefaultCustomerAddressCommand(Guid Actor, Guid AddressId) : IRequest<IReadOnlyList<AddressDto>>;

public sealed class CustomerAccountHandlers(ICustomerAccount account, ICustomerAvatarStore avatars) :
    IRequestHandler<GetCustomerAccountQuery, CustomerAccountDto>,
    IRequestHandler<UpdateCustomerProfileCommand, CustomerAccountDto>,
    IRequestHandler<GetCustomerAvatarQuery, byte[]?>,
    IRequestHandler<SaveCustomerAvatarCommand, CustomerAccountDto>,
    IRequestHandler<RemoveCustomerAvatarCommand, CustomerAccountDto>,
    IRequestHandler<ListCustomerAddressesQuery, IReadOnlyList<AddressDto>>,
    IRequestHandler<SaveCustomerAddressCommand, IReadOnlyList<AddressDto>>,
    IRequestHandler<RemoveCustomerAddressCommand, IReadOnlyList<AddressDto>>,
    IRequestHandler<SetDefaultCustomerAddressCommand, IReadOnlyList<AddressDto>>
{
    public async Task<CustomerAccountDto> Handle(GetCustomerAccountQuery request, CancellationToken ct)
    {
        var profile = await account.Profile(request.Actor, ct);
        return new CustomerAccountDto(profile, avatars.Exists(request.Actor));
    }

    public async Task<CustomerAccountDto> Handle(UpdateCustomerProfileCommand request, CancellationToken ct)
    {
        var profile = await account.Update(request.Actor, request.Profile, ct);
        return new CustomerAccountDto(profile, avatars.Exists(request.Actor));
    }

    public Task<byte[]?> Handle(GetCustomerAvatarQuery request, CancellationToken ct) =>
        avatars.Read(request.Actor, ct);

    public async Task<CustomerAccountDto> Handle(SaveCustomerAvatarCommand request, CancellationToken ct)
    {
        var profile = await account.Profile(request.Actor, ct);
        await avatars.Save(request.Actor, request.Png, ct);
        return new CustomerAccountDto(profile, true);
    }

    public async Task<CustomerAccountDto> Handle(RemoveCustomerAvatarCommand request, CancellationToken ct)
    {
        var profile = await account.Profile(request.Actor, ct);
        if (avatars.Exists(request.Actor))
            avatars.Remove(request.Actor);
        return new CustomerAccountDto(profile, false);
    }

    public Task<IReadOnlyList<AddressDto>> Handle(ListCustomerAddressesQuery request, CancellationToken ct) =>
        account.Addresses(request.Actor, ct);

    public Task<IReadOnlyList<AddressDto>> Handle(SaveCustomerAddressCommand request, CancellationToken ct) =>
        account.SaveAddress(request.Actor, request.AddressId, request.Address, ct);

    public Task<IReadOnlyList<AddressDto>> Handle(RemoveCustomerAddressCommand request, CancellationToken ct) =>
        account.RemoveAddress(request.Actor, request.AddressId, ct);

    public Task<IReadOnlyList<AddressDto>> Handle(SetDefaultCustomerAddressCommand request, CancellationToken ct) =>
        account.DefaultAddress(request.Actor, request.AddressId, ct);
}
