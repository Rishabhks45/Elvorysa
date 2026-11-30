namespace Elvorysa.Domain.Settings;
public sealed class PushDevice
{
    public Guid Id {get;set;}
    public Guid UserId {get;set;}
    public Guid SessionId {get;set;}
    public Guid Generation {get;set;}
    public string Token {get;set;}="";
    public string Platform {get;set;}="";
    public DateTimeOffset RegisteredAt {get;set;}
    public DateTimeOffset LastSeenAt {get;set;}
}
public sealed class PushDelivery
{
    public Guid Id {get;set;}
    public Guid EventId {get;set;}
    public Guid DeviceId {get;set;}
    public Guid Generation {get;set;}
    public string Status {get;set;}="Pending";
    public int Attempts {get;set;}
    public DateTimeOffset NextAttemptAt {get;set;}
    public DateTimeOffset? LeaseUntil {get;set;}
    public Guid? LeaseId {get;set;}
}
