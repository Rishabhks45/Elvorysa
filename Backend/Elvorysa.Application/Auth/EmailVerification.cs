using MediatR;
namespace Elvorysa.Application.Auth;
public interface IEmailVerificationSender
{
    bool IsConfigured {get;}
    Task SendAsync(string email,string code,CancellationToken ct);
}
public interface IEmailVerificationService
{
    Task<bool> Send(Guid userId,CancellationToken ct);
    Task<bool> Confirm(Guid userId,string code,CancellationToken ct);
}
public sealed record SendEmailVerificationCommand(Guid UserId):IRequest<bool>;
public sealed record ConfirmEmailVerificationCommand(Guid UserId,string Code):IRequest<bool>;
public sealed class EmailVerificationHandlers(IEmailVerificationService service):
    IRequestHandler<SendEmailVerificationCommand,bool>,IRequestHandler<ConfirmEmailVerificationCommand,bool>
{
    public Task<bool> Handle(SendEmailVerificationCommand x,CancellationToken ct)=>service.Send(x.UserId,ct);
    public Task<bool> Handle(ConfirmEmailVerificationCommand x,CancellationToken ct)=>service.Confirm(x.UserId,x.Code,ct);
}
