using Elvorysa.Contracts;
using MediatR;
namespace Elvorysa.Application.Settings;
public interface IPushDevices
{
    Task<PushDevicePreference> Register(Guid actor,Guid session,RegisterPushDeviceRequest input,CancellationToken ct);
    Task<PushDevicePreference> Remove(Guid actor,Guid session,Guid installation,CancellationToken ct);
}
public sealed record RegisterPushDeviceCommand(Guid Actor,Guid Session,RegisterPushDeviceRequest Input):IRequest<PushDevicePreference>;
public sealed record RemovePushDeviceCommand(Guid Actor,Guid Session,Guid Installation):IRequest<PushDevicePreference>;
public sealed class PushDeviceHandlers(IPushDevices devices):
    IRequestHandler<RegisterPushDeviceCommand,PushDevicePreference>,IRequestHandler<RemovePushDeviceCommand,PushDevicePreference>
{
    public Task<PushDevicePreference> Handle(RegisterPushDeviceCommand x,CancellationToken ct)=>devices.Register(x.Actor,x.Session,x.Input,ct);
    public Task<PushDevicePreference> Handle(RemovePushDeviceCommand x,CancellationToken ct)=>devices.Remove(x.Actor,x.Session,x.Installation,ct);
}
