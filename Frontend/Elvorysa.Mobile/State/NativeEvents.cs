using Elvorysa.Mobile.Configuration;
namespace Elvorysa.Mobile.State;

// One app-window event bridge; queue an external catalog route until the router is ready.
public static class NativeEvents
{
    private static readonly object Sync = new();
    private static string? pending;
    public static event Action? LinkReceived;
    public static event Action? Resumed;
    public static Func<bool>? Back { get; set; }
    public static bool Receive(string? url)
    {
        var route = DeepLinks.Route(url);
        if (route is null) return false;
        lock (Sync) pending = route;
        LinkReceived?.Invoke();
        return true;
    }
    public static string? TakeLink() { lock (Sync) { var route = pending; pending = null; return route; } }
    public static void Resume() => Resumed?.Invoke();
    public static bool TryBack() => Back?.Invoke() == true;
}
