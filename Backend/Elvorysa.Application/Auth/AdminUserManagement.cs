using Elvorysa.Contracts;
using FluentValidation;
using MediatR;

namespace Elvorysa.Application.Auth;

public sealed class AdminUserManagementException(string message, int status = 400) : Exception(message)
{
    public int Status { get; } = status;
}

public interface IAdminUserManagement
{
    Task<PageResult<AdminUserDto>> ListAsync(UserRole role, AdminUserSearch search, CancellationToken ct);
    Task<AdminUserDto> CreateBackofficeAsync(CreateBackofficeRequest request, Guid actor, string? ip, CancellationToken ct);
    Task SetStatusAsync(Guid id, UserRole role, bool active, Guid actor, string? ip, CancellationToken ct);
    Task<PageResult<AdminActivityLogDto>> ActivityAsync(ActivityLogSearch search, CancellationToken ct);
}

public sealed record ListManagedUsersQuery(UserRole Role, AdminUserSearch Search) : IRequest<PageResult<AdminUserDto>>;
public sealed record CreateBackofficeCommand(CreateBackofficeRequest Request, Guid Actor, string? Ip) : IRequest<AdminUserDto>;
public sealed record SetManagedUserStatusCommand(Guid Id, UserRole Role, bool IsActive, Guid Actor, string? Ip) : IRequest;
public sealed record ListActivityLogsQuery(ActivityLogSearch Search) : IRequest<PageResult<AdminActivityLogDto>>;

public sealed class AdminUserManagementHandlers(IAdminUserManagement users) :
    IRequestHandler<ListManagedUsersQuery, PageResult<AdminUserDto>>,
    IRequestHandler<CreateBackofficeCommand, AdminUserDto>,
    IRequestHandler<SetManagedUserStatusCommand>,
    IRequestHandler<ListActivityLogsQuery, PageResult<AdminActivityLogDto>>
{
    public Task<PageResult<AdminUserDto>> Handle(ListManagedUsersQuery q, CancellationToken ct) => users.ListAsync(q.Role, q.Search, ct);
    public Task<AdminUserDto> Handle(CreateBackofficeCommand q, CancellationToken ct) => users.CreateBackofficeAsync(q.Request, q.Actor, q.Ip, ct);
    public Task Handle(SetManagedUserStatusCommand q, CancellationToken ct) => users.SetStatusAsync(q.Id, q.Role, q.IsActive, q.Actor, q.Ip, ct);
    public Task<PageResult<AdminActivityLogDto>> Handle(ListActivityLogsQuery q, CancellationToken ct) => users.ActivityAsync(q.Search, ct);
}

public sealed class AdminUserSearchValidator : AbstractValidator<AdminUserSearch>
{
    public AdminUserSearchValidator()
    {
        RuleFor(x => x.Query).MaximumLength(200);
        RuleFor(x => x.Page).InclusiveBetween(1, 10000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}
public sealed class CreateBackofficeValidator : AbstractValidator<CreateBackofficeRequest>
{
    public CreateBackofficeValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).Must(AuthInput.ValidEmail).WithMessage("Enter a valid email address.");
        RuleFor(x => x.Password).Must(AuthInput.ValidPassword).WithMessage("Use a password with 12 to 128 characters.");
    }
}
public sealed class ActivityLogSearchValidator : AbstractValidator<ActivityLogSearch>
{
    public ActivityLogSearchValidator()
    {
        RuleFor(x => x.Query).MaximumLength(200);
        RuleFor(x => x.Page).InclusiveBetween(1, 10000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}
