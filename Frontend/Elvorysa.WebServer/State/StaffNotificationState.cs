using Elvorysa.Contracts;
using Elvorysa.WebServer.Models;
using Elvorysa.WebServer.Services.Notifications;
using Microsoft.JSInterop;
namespace Elvorysa.WebServer.State;

// The feed is server-backed; read markers are scoped to the signed-in staff user and browser.
public sealed class StaffNotificationState(IStaffNotificationService service,UiSession session,IJSRuntime js)
{
    private readonly HashSet<string> seen=new(StringComparer.Ordinal);
    private Guid? owner;
    private bool busy;
    private string StorageKey=>"elvorysa.staffNotifications.v1."+owner;
    public StaffOrderNotificationDto[] Items { get; private set; }=[];
    public string Error { get; private set; }="";
    public int? LowStockCount { get; private set; }
    public bool Loaded { get; private set; }
    public int Unread=>Items.Count(x=>!IsRead(x));
    public event Action? Changed;
    public static string Key(StaffOrderNotificationDto item)=>item.Kind+":"+item.Id;
    public bool IsRead(StaffOrderNotificationDto item)=>seen.Contains(Key(item));
    public async Task RefreshAsync()
    {
        if(busy)return;
        if(!session.Staff){Items=[];seen.Clear();owner=null;Loaded=false;Error="";LowStockCount=null;Changed?.Invoke();return;}
        var user=session.User?.Id;
        busy=true;
        try
        {
            if(owner!=user)
            {
                owner=user;Items=[];seen.Clear();Loaded=false;Error="";LowStockCount=null;
                Changed?.Invoke();
                try
                {
                    var raw=await js.InvokeAsync<string?>("localStorage.getItem",StorageKey);
                    if(!string.IsNullOrWhiteSpace(raw)&&raw.Length<50000)
                        seen.UnionWith(System.Text.Json.JsonSerializer.Deserialize<string[]>(raw)??[]);
                }
                catch{}
            }
            var list=await service.GetAsync();
            if(session.Staff&&user==session.User?.Id){Items=list;Loaded=true;Error="";}
            if(session.Staff&&user==session.User?.Id)
            {
                try
                {
                    var summary=await service.GetInventorySummaryAsync();
                    if(session.Staff&&user==session.User?.Id)LowStockCount=summary.LowStockCount;
                }
                catch{}
            }
            else{Items=[];seen.Clear();owner=null;Loaded=false;Error="";LowStockCount=null;}
        }
        catch
        {
            if(user==session.User?.Id&&session.Staff)Error="Unable to refresh notifications. Retrying automatically.";
            else{Items=[];seen.Clear();owner=null;Loaded=false;Error="";LowStockCount=null;}
        }
        finally{busy=false;Changed?.Invoke();}
    }
    private async Task PersistAsync()
    {
        if(!session.Staff||owner!=session.User?.Id)return;
        try{await js.InvokeVoidAsync("localStorage.setItem",StorageKey,System.Text.Json.JsonSerializer.Serialize(seen.TakeLast(200).ToArray()));}catch{}
    }
    public async Task MarkAllAsync(){if(!session.Staff||owner!=session.User?.Id)return;foreach(var x in Items)seen.Add(Key(x));Changed?.Invoke();await PersistAsync();}
    public async Task MarkReadAsync(StaffOrderNotificationDto item){if(!session.Staff||owner!=session.User?.Id)return;seen.Add(Key(item));Changed?.Invoke();await PersistAsync();}
}
