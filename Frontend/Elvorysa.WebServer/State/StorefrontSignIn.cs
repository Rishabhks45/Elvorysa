namespace Elvorysa.WebServer.Models;

public sealed class StorefrontSignIn
{
    public event Func<string?, Func<Task>?, bool>? OpenRequested;

    // False means the current layout has no interactive popup; follow the normal link.
    public bool TryOpen(string? destination = null, Func<Task>? afterSignIn = null) =>
        OpenRequested?.Invoke(destination, afterSignIn) == true;

    internal static string? SafeDestination(string? value) =>
        value is { Length: > 0 } && value[0] == '/' && !value.StartsWith("//", StringComparison.Ordinal)
        && !value.Contains('\\') && !value.Any(char.IsControl)
        && !value.StartsWith("/admin", StringComparison.OrdinalIgnoreCase)
        ? value : null;
}
