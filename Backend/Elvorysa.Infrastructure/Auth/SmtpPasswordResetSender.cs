using System.Net;
using System.Net.Mail;
using Elvorysa.Application.Auth;
using Microsoft.Extensions.Options;

namespace Elvorysa.Infrastructure.Auth;

public sealed class SmtpResetOptions
{
    public bool Enabled { get; set; }
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public string From { get; set; } = "";
    public string ResetPageUrl { get; set; } = "";
}

public sealed class SmtpPasswordResetSender(IOptions<SmtpResetOptions> options) : IPasswordResetSender
{
    private readonly SmtpResetOptions _settings = options.Value;
    public bool IsConfigured => _settings.Enabled && !string.IsNullOrWhiteSpace(_settings.Host)
        && _settings.Port is > 0 and <= 65535 && !string.IsNullOrWhiteSpace(_settings.Username)
        && !string.IsNullOrWhiteSpace(_settings.Password) && MailAddress.TryCreate(_settings.From, out _)
        && Uri.TryCreate(_settings.ResetPageUrl, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps && string.IsNullOrEmpty(uri.UserInfo)
        && string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment);

    public async Task SendAsync(string email, string token, CancellationToken ct)
    {
        if (!IsConfigured) throw new InvalidOperationException("Password reset delivery is not configured.");
        // The URL is fixed by trusted server configuration, never the Host header.
        var link = new UriBuilder(_settings.ResetPageUrl) { Query = "token=" + Uri.EscapeDataString(token) }.Uri;
        using var mail = new MailMessage(_settings.From, email)
        {
            Subject = "Reset your ELVORYSA password",
            Body = $"Use this link within 30 minutes to reset your password:\n{link}\n\nIf you did not request this, you can ignore this email.",
            IsBodyHtml = false
        };
        using var client = new SmtpClient(_settings.Host, _settings.Port)
        {
            EnableSsl = true, UseDefaultCredentials = false,
            Credentials = new NetworkCredential(_settings.Username, _settings.Password)
        };
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        await client.SendMailAsync(mail, timeout.Token);
    }
}
