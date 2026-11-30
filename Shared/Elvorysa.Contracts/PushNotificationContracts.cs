namespace Elvorysa.Contracts;
public sealed record RegisterPushDeviceRequest(Guid InstallationId,string Token,string Platform);
public sealed record PushDevicePreference(bool Registered);
