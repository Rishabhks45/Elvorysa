namespace Elvorysa.Mobile.Authentication;

public interface IRefreshCredentialStore
{
    Task<string?> ReadAsync();
    Task WriteAsync(string credential);
    void Remove();
}
