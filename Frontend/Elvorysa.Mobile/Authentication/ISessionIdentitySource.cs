namespace Elvorysa.Mobile.Authentication;

// A new object represents each sign-in, even when the same customer signs in again.
public sealed record SessionIdentity(Guid UserId);
public interface ISessionIdentitySource
{
    SessionIdentity? Identity { get; }
    event Action? Changed;
}
