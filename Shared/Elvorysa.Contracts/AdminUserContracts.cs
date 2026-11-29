namespace Elvorysa.Contracts;

public sealed record AdminUserSearch(string? Query = null, bool? IsActive = null, int Page = 1, int PageSize = 24);
public sealed record AdminUserDto(Guid Id, string FirstName, string LastName, string Email, string? Mobile, UserRole Role, bool IsActive, bool EmailVerified, DateTimeOffset CreatedAt, DateTimeOffset? LastLoginAt);
public sealed class CreateBackofficeRequest
{
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
}
public sealed record SetManagedUserStatusRequest([property: System.Text.Json.Serialization.JsonRequired] bool IsActive);
public sealed record ActivityLogSearch(string? Query = null, Guid? UserId = null, int Page = 1, int PageSize = 24);
public sealed record AdminActivityLogDto(Guid Id, DateTimeOffset CreatedAt, Guid? UserId, string? ActorName, string Action, string EntityName, Guid? EntityId);
