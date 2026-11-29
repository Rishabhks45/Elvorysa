namespace Elvorysa.Domain.Settings;

public sealed class EmailOutbox
{
    public Guid Id {get;set;}=Guid.NewGuid();
    public string EventKey {get;set;}="";
    public string Code {get;set;}="";
    public Guid UserId {get;set;}
    public Guid? OrderId {get;set;}
    public Guid? CartId {get;set;}
    public string PayloadJson {get;set;}="{}";
    public DateTimeOffset CreatedAt {get;set;}
    public DateTimeOffset NextAttemptAt {get;set;}
    public DateTimeOffset? LeaseUntil {get;set;}
    public Guid? LeaseId {get;set;}
    public int Attempts {get;set;}
    public string Status {get;set;}="Pending";
    public string? LastResult {get;set;}
    public DateTimeOffset? CompletedAt {get;set;}
}
