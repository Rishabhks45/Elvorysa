using Elvorysa.Contracts;
using MediatR;

namespace Elvorysa.Application.Auth;

public sealed record RegisterCommand(RegisterRequest Request, string? Ip) : IRequest<AuthResult>;
public sealed record LoginCommand(LoginRequest Request, string? Ip) : IRequest<AuthResult>;
public sealed record RefreshCommand(RefreshTokenRequest Request, string? Ip) : IRequest<AuthResult>;
public sealed record ForgotPasswordCommand(ForgotPasswordRequest Request) : IRequest<AuthResult>;
public sealed record ResetPasswordCommand(ResetPasswordRequest Request) : IRequest<AuthResult>;
public sealed record LogoutCommand(Guid UserId, Guid SessionId, string? Ip, bool AllSessions = false) : IRequest;
public sealed record RevokeUserSessionsCommand(Guid ActorId, Guid TargetUserId, string? Ip) : IRequest;
public sealed record GetProfileQuery(Guid UserId) : IRequest<UserProfileDto?>;
public sealed record UpdateStaffProfileCommand(Guid UserId,UpdateProfileRequest Input):IRequest<UserProfileDto?>;

public sealed class AuthHandlers(IAuthService auth) :
    IRequestHandler<RegisterCommand, AuthResult>,
    IRequestHandler<LoginCommand, AuthResult>,
    IRequestHandler<RefreshCommand, AuthResult>,
    IRequestHandler<ForgotPasswordCommand, AuthResult>,
    IRequestHandler<ResetPasswordCommand, AuthResult>,
    IRequestHandler<LogoutCommand>,
    IRequestHandler<RevokeUserSessionsCommand>,
    IRequestHandler<UpdateStaffProfileCommand,UserProfileDto?>,
    IRequestHandler<GetProfileQuery, UserProfileDto?>
{
    public Task<AuthResult> Handle(RegisterCommand x, CancellationToken ct) => auth.RegisterAsync(x.Request, x.Ip, ct);
    public Task<AuthResult> Handle(LoginCommand x, CancellationToken ct) => auth.LoginAsync(x.Request, x.Ip, ct);
    public Task<AuthResult> Handle(RefreshCommand x, CancellationToken ct) => auth.RefreshAsync(x.Request, x.Ip, ct);
    public Task<AuthResult> Handle(ForgotPasswordCommand x, CancellationToken ct) => auth.ForgotAsync(x.Request, ct);
    public Task<AuthResult> Handle(ResetPasswordCommand x, CancellationToken ct) => auth.ResetAsync(x.Request, ct);
    public Task Handle(LogoutCommand x, CancellationToken ct) => x.AllSessions ? auth.LogoutAllAsync(x.UserId, x.Ip, ct) : auth.LogoutAsync(x.UserId, x.SessionId, x.Ip, ct);
    public Task Handle(RevokeUserSessionsCommand x, CancellationToken ct) => auth.RevokeUserSessionsAsync(x.ActorId, x.TargetUserId, x.Ip, ct);
    public Task<UserProfileDto?> Handle(GetProfileQuery x, CancellationToken ct) => auth.GetProfileAsync(x.UserId, ct);
    public Task<UserProfileDto?> Handle(UpdateStaffProfileCommand x,CancellationToken ct)=>auth.UpdateStaffProfileAsync(x.UserId,x.Input,ct);
}
