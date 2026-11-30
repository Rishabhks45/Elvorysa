using Elvorysa.Contracts;
namespace Elvorysa.WebServer.Models;

// Circuit-scoped session state. The existing BFF remains the authority for credentials.
public sealed class UiSession(UiApi api)
{
    private Task? _loadTask;
    private long _generation;
    public UserProfileDto? User { get; private set; }
    public bool Ready { get; private set; }
    public long Version => _generation;
    public Task EnsureAsync()=>Ready?Task.CompletedTask:LoadAsync();
    public bool Staff => User?.Role is UserRole.Admin or UserRole.BackofficeUser;
    public bool Admin => User?.Role == UserRole.Admin;
    public event Action? Changed;
    public event Action? ProfileChanged;
    public void NotifyProfileChanged()=>ProfileChanged?.Invoke();

    public Task LoadAsync() => _loadTask is { IsCompleted: false } ? _loadTask : (_loadTask = LoadCoreAsync(_generation));

    private async Task LoadCoreAsync(long generation)
    {
        UserProfileDto? profile;
        try { profile = await api.Get<UserProfileDto>("auth/me"); }
        catch (UiApiException e) when (e.Status == 401) { profile = null; }
        if (generation != _generation) return;
        var changed = !Ready || User != profile;
        if(!Ready||User?.Id!=profile?.Id)++_generation;
        User = profile;
        Ready = true;
        if (changed) Changed?.Invoke();
    }
    public async Task SignInAsync(string action, object input)
    {
        ++_generation;
        var profile = await api.Send<UserProfileDto>("POST", action, input);
        ++_generation;
        _loadTask = null;
        User = profile;
        Ready = true;
        Changed?.Invoke();
    }
    public async Task SignOutAsync()
    {
        ++_generation;
        try { await api.Send<bool>("POST", "backend/auth/logout"); }
        catch (UiApiException e) when (e.Status == 401) { }
        ++_generation;
        _loadTask = null;
        User = null;
        Ready = true;
        Changed?.Invoke();
    }
}
