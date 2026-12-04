namespace Elvorysa.WebServer.Models;

public sealed class StorefrontToasts : IDisposable
{
    public sealed record Toast(Guid Id, string Tone, string Title, string? Message, string? Href, string? Action, bool Leaving = false);
    private readonly object gate = new();
    private readonly List<Toast> items = [];
    private readonly CancellationTokenSource lifetime = new();
    private bool disposed;

    public event Action? Changed;
    public IReadOnlyList<Toast> Current { get { lock (gate) return items.ToArray(); } }

    public void Success(string title, string? message = null, string? href = null, string? action = null)
        => Show("success", title, message, href, action);

    public void Error(string title, string? message = null)
        => Show("error", title, message, null, null);

    private void Show(string tone, string title, string? message, string? href, string? action)
    {
        var toast = new Toast(Guid.NewGuid(), tone, title, message, href, action);
        CancellationToken token;
        lock (gate)
        {
            if (disposed) return;
            // Coalesce repeat status after a rapid series of identical actions.
            items.RemoveAll(x => x.Tone == tone && x.Title == title && x.Href == href && (tone != "error" || x.Message == message));
            items.Add(toast);
            if (items.Count > 3) items.RemoveAt(0);
            token = lifetime.Token;
        }
        Changed?.Invoke();
        // Every success briefly confirms the action, even with a link.
        if (tone == "success")
            _ = Expire(toast.Id, token);
    }

    private async Task Expire(Guid id, CancellationToken token)
    {
        try
        {
            await Task.Delay(1300, token);
            lock (gate)
            {
                if (disposed) return;
                var index = items.FindIndex(x => x.Id == id);
                if (index < 0) return;
                items[index] = items[index] with { Leaving = true };
            }
            Changed?.Invoke();
            await Task.Delay(200, token);
            Dismiss(id);
        }
        catch (OperationCanceledException) { }
    }

    public void Dismiss(Guid id)
    {
        lock (gate)
        {
            if (disposed || items.RemoveAll(x => x.Id == id) == 0) return;
        }
        Changed?.Invoke();
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            lifetime.Cancel();
            lifetime.Dispose();
            items.Clear();
            Changed = null;
        }
    }
}
