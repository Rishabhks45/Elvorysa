using System.Net;
using System.Net.Mail;
using Elvorysa.Application.Auth;
using Microsoft.Extensions.Options;
namespace Elvorysa.Infrastructure.Auth;

public sealed class SmtpEmailVerificationSender(IOptions<SmtpResetOptions> options):IEmailVerificationSender
{
    private readonly SmtpResetOptions settings=options.Value;
    public bool IsConfigured=>settings.Enabled&&!string.IsNullOrWhiteSpace(settings.Host)&&settings.Port is >0 and <=65535&&
        !string.IsNullOrWhiteSpace(settings.Username)&&!string.IsNullOrWhiteSpace(settings.Password)&&MailAddress.TryCreate(settings.From,out _);
    public async Task SendAsync(string email,string code,CancellationToken ct)
    {
        if(!IsConfigured)throw new InvalidOperationException("Verification email delivery is not configured.");
        using var mail=new MailMessage(settings.From,email){Subject="Verify your ELVORYSA email",
            Body="Copy this verification code into My account within 30 minutes:\n\n"+code+"\n\nIf you did not request this, ignore this message.",IsBodyHtml=false};
        using var client=new SmtpClient(settings.Host,settings.Port){EnableSsl=true,UseDefaultCredentials=false,Credentials=new NetworkCredential(settings.Username,settings.Password)};
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);timeout.CancelAfter(TimeSpan.FromSeconds(20));
        await client.SendMailAsync(mail,timeout.Token);
    }
}
