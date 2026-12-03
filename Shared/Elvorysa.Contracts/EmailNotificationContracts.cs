namespace Elvorysa.Contracts;
public sealed record EmailDeliveryDto(Guid Id,string Code,string Status,int Attempts,DateTimeOffset CreatedAt,DateTimeOffset NextAttemptAt,DateTimeOffset? CompletedAt,string? LastResult);
public sealed record EmailDeliveryOverview(bool Enabled,bool Configured,bool RecoveryEnabled,PageResult<EmailDeliveryDto> Logs);
public sealed record CartReminderPreference(bool Enabled);
public sealed record EmailTemplatePreset(string Code,string Subject,string Body,string[] Variables);
public sealed record EmailTemplateTestInput(string Code,string Subject,string Body);
public sealed record RenderedEmailTemplate(string Subject,string Body);
