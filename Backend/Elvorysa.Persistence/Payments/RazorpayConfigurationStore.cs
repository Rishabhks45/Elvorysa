using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using Elvorysa.Domain.Identity;
using Elvorysa.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace Elvorysa.Persistence.Payments;

public sealed class RazorpayConfigurationStore(ElvorysaDbContext db, IGatewaySecretProtector protector, TimeProvider clock) : IRazorpayConfigurationStore, IRazorpayCredentialReader
{
    private const string Provider = "Razorpay";
    private static string ModeName(PaymentGatewayMode mode) => Enum.IsDefined(mode) ? mode.ToString() : throw new GatewayConfigurationException("Invalid payment mode.");
    private static string Context(string mode, string field) => $"Elvorysa:PaymentGateway:Razorpay:{mode}:{field}";
    private static RazorpayConfigurationDto Dto(PaymentGatewayConfiguration row) => new(Enum.Parse<PaymentGatewayMode>(row.Mode), row.KeyId, !string.IsNullOrEmpty(row.KeySecretEncrypted), !string.IsNullOrEmpty(row.WebhookSecretEncrypted), row.UpdatedAt, row.WebhookAccountId, row.PreviousWebhookSecretExpiresAt);
    public async Task<IReadOnlyList<RazorpayConfigurationDto>> ListAsync(CancellationToken ct)
    {
        var rows = await db.PaymentGatewayConfigurations.AsNoTracking().Where(x => x.Provider == Provider).OrderBy(x => x.Mode)
            .Select(x => new { x.Mode, x.KeyId, HasKey = x.KeySecretEncrypted != "", HasWebhook = x.WebhookSecretEncrypted != null && x.WebhookSecretEncrypted != "", x.UpdatedAt, x.WebhookAccountId, x.PreviousWebhookSecretExpiresAt }).ToListAsync(ct);
        return rows.Select(x => new RazorpayConfigurationDto(Enum.Parse<PaymentGatewayMode>(x.Mode), x.KeyId, x.HasKey, x.HasWebhook, x.UpdatedAt, x.WebhookAccountId, x.PreviousWebhookSecretExpiresAt)).ToArray();
    }
    public async Task<RazorpayConfigurationDto> SaveAsync(PaymentGatewayMode mode, SaveRazorpayConfigurationRequest input, Guid actor, CancellationToken ct)
    {
        var name = ModeName(mode);
        var id = input.KeyId?.Trim() ?? "";
        var prefix = mode == PaymentGatewayMode.Test ? "rzp_test_" : "rzp_live_";
        if (id.Length <= prefix.Length || id.Length > 150 || !id.StartsWith(prefix, StringComparison.Ordinal) || !id[prefix.Length..].All(char.IsAsciiLetterOrDigit))
            throw new GatewayConfigurationException("Key ID must match the selected Razorpay mode.");
        foreach (var secret in new[] { input.KeySecret, input.WebhookSecret })
            if (secret is not null && (string.IsNullOrWhiteSpace(secret) || secret.Length > 512))
                throw new GatewayConfigurationException("Secret must be nonempty and at most 512 characters.");
        var account = input.WebhookAccountId?.Trim();
        if (account is not null && (account.Length <= 4 || account.Length > 100 || !account.StartsWith("acc_", StringComparison.Ordinal) || !account[4..].All(char.IsAsciiLetterOrDigit)))
            throw new GatewayConfigurationException("Invalid Razorpay account ID.");
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(721948564)", ct);
        var row = await db.PaymentGatewayConfigurations.SingleOrDefaultAsync(x => x.Provider == Provider && x.Mode == name, ct);
        if ((row is null || row.KeyId != id) && input.KeySecret is null)
            throw new GatewayConfigurationException("A new Key Secret is required for a new or changed Key ID.");
        if (row is null)
        {
            row = new PaymentGatewayConfiguration { Provider = Provider, Mode = name, CreatedAt = clock.GetUtcNow() };
            db.PaymentGatewayConfigurations.Add(row);
        }
        row.KeyId = id;
        if (input.KeySecret is not null) row.KeySecretEncrypted = protector.Protect(input.KeySecret, Context(name, "api"));
        else _ = protector.Unprotect(row.KeySecretEncrypted, Context(name, "api"));
        if (input.WebhookSecret is not null)
        {
            if (input.WebhookSecret.Length < 16 || input.WebhookSecret == input.KeySecret || input.WebhookSecret == protector.Unprotect(row.KeySecretEncrypted, Context(name, "api")))
                throw new GatewayConfigurationException("Use an independent webhook secret of at least 16 characters.");
            var otherMode = mode == PaymentGatewayMode.Test ? "Live" : "Test";
            var other = await db.PaymentGatewayConfigurations.AsNoTracking().SingleOrDefaultAsync(x => x.Provider == Provider && x.Mode == otherMode, ct);
            if (other?.WebhookSecretEncrypted is { } otherCipher && input.WebhookSecret == protector.Unprotect(otherCipher, Context(otherMode, "webhook")))
                throw new GatewayConfigurationException("Test and Live webhook secrets must differ.");
            if (other?.PreviousWebhookSecretEncrypted is { } otherPrevious && other.PreviousWebhookSecretExpiresAt > clock.GetUtcNow() && input.WebhookSecret == protector.Unprotect(otherPrevious, Context(otherMode, "webhook")))
                throw new GatewayConfigurationException("Test and Live webhook secrets must differ.");
            var existing = row.WebhookSecretEncrypted is null ? null : protector.Unprotect(row.WebhookSecretEncrypted, Context(name, "webhook"));
            if (existing != input.WebhookSecret)
            {
                if (row.PreviousWebhookSecretExpiresAt > clock.GetUtcNow())
                    throw new GatewayConfigurationException("Previous webhook secret is still within its retry grace period.", 409);
                row.PreviousWebhookSecretEncrypted = row.WebhookSecretEncrypted;
                row.PreviousWebhookSecretExpiresAt = existing is null ? null : clock.GetUtcNow().AddHours(48);
                row.WebhookSecretEncrypted = protector.Protect(input.WebhookSecret, Context(name, "webhook"));
            }
        }
        else if (row.WebhookSecretEncrypted is not null) _ = protector.Unprotect(row.WebhookSecretEncrypted, Context(name, "webhook"));
        if (account is not null) row.WebhookAccountId = account;
        if (row.PreviousWebhookSecretExpiresAt <= clock.GetUtcNow())
        {
            row.PreviousWebhookSecretEncrypted = null; row.PreviousWebhookSecretExpiresAt = null;
        }
        row.UpdatedAt = clock.GetUtcNow(); row.UpdatedBy = actor;
        // Never include credentials or ciphertext in activity logs.
        db.UserActivityLogs.Add(new UserActivityLog { UserId = actor, EntityId = row.Id, EntityName = "PaymentGatewayConfiguration", Action = "Razorpay" + name + "ConfigurationSaved", CreatedAt = clock.GetUtcNow() });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Dto(row);
    }
    public async Task<RazorpayCredentials> ReadAsync(PaymentGatewayMode mode, CancellationToken ct)
    {
        var name = ModeName(mode);
        var row = await db.PaymentGatewayConfigurations.AsNoTracking().SingleOrDefaultAsync(x => x.Provider == Provider && x.Mode == name, ct)
            ?? throw new GatewayConfigurationException("Razorpay mode has not been configured.", 503);
        return new RazorpayCredentials(row.KeyId, protector.Unprotect(row.KeySecretEncrypted, Context(name, "api")),
            row.WebhookSecretEncrypted is null ? null : protector.Unprotect(row.WebhookSecretEncrypted, Context(name, "webhook")));
    }
}
