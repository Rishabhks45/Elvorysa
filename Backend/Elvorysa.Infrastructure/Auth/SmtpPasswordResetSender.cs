using System.Net;
using System.Net.Mail;
using Elvorysa.Application.Auth;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Elvorysa.Infrastructure.Auth;

public sealed class SmtpResetOptions
{
    public bool Enabled { get; set; }
    public string BaseUrl { get; set; } = "";
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public string From { get; set; } = "";
    public string ResetPageUrl { get; set; } = "";
}

public sealed class SmtpPasswordResetSender(IOptions<SmtpResetOptions> options, IHostEnvironment env) : IPasswordResetSender
{
    private readonly SmtpResetOptions _settings = options.Value;

    public bool IsConfigured => _settings.Enabled && !string.IsNullOrWhiteSpace(_settings.Host)
        && _settings.Port is > 0 and <= 65535 && !string.IsNullOrWhiteSpace(_settings.Username)
        && !string.IsNullOrWhiteSpace(_settings.Password) && MailAddress.TryCreate(_settings.From, out _)
        && TryResolveResetUri(out _);

    public async Task SendAsync(string email, string token, CancellationToken ct)
    {
        if (!IsConfigured || !TryResolveResetUri(out var resetUri))
            throw new InvalidOperationException("Password reset delivery is not configured.");
        // The URL is fixed by trusted server configuration, never the Host header.
        var link = new UriBuilder(resetUri!) { Query = "token=" + Uri.EscapeDataString(token) }.Uri;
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

    private bool TryResolveResetUri(out Uri? resetUri)
    {
        resetUri = null;
        if (string.IsNullOrWhiteSpace(_settings.ResetPageUrl))
            return false;

        Uri? candidate;
        var trimmed = _settings.ResetPageUrl.Trim();
        if (trimmed.StartsWith('/'))
        {
            if (!Uri.TryCreate(_settings.BaseUrl, UriKind.Absolute, out var baseUri) || !IsTrustedUri(baseUri, requireRootPath: true))
                return false;
            if (!Uri.TryCreate(baseUri, trimmed, out candidate))
                return false;
        }
        else if (!Uri.TryCreate(trimmed, UriKind.Absolute, out candidate))
        {
            return false;
        }

        if (!IsTrustedUri(candidate, requireRootPath: false))
            return false;

        resetUri = candidate;
        return true;
    }

    private bool IsTrustedUri(Uri uri, bool requireRootPath) =>
        (uri.Scheme == Uri.UriSchemeHttps || (env.IsDevelopment() && uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback))
        && string.IsNullOrEmpty(uri.UserInfo)
        && string.IsNullOrEmpty(uri.Query)
        && string.IsNullOrEmpty(uri.Fragment)
        && (!requireRootPath || uri.AbsolutePath == "/");
}
