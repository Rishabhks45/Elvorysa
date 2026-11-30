namespace Elvorysa.Contracts;
public sealed record EmailDeliveryDto(Guid Id,string Code,string Status,int Attempts,DateTimeOffset CreatedAt,DateTimeOffset NextAttemptAt,DateTimeOffset? CompletedAt,string? LastResult,bool CanRetry=false);
public sealed record EmailDeliveryOverview(bool Enabled,bool Configured,bool RecoveryEnabled,PageResult<EmailDeliveryDto> Logs);
public sealed record CartReminderPreference(bool Enabled);
