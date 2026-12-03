using Elvorysa.Contracts;
using MediatR;
using System.Text.RegularExpressions;
using System.Net.Mail;
using Elvorysa.Application.Catalog;

namespace Elvorysa.Application.Settings;

public sealed class EmailNotificationOptions
{
    public bool Enabled {get;set;}
    public bool RecoveryEnabled {get;set;}
    public DateTimeOffset? DeliverEventsAfterUtc {get;set;}
    public string Host {get;set;}="";
    public int Port {get;set;}=587;
    public string Username {get;set;}="";
    public string Password {get;set;}="";
    public string From {get;set;}="";
    public string StoreOrigin {get;set;}="";
    public bool Configured=>DeliverEventsAfterUtc.HasValue&&!string.IsNullOrWhiteSpace(Host)&&Port is >0 and <=65535&&
        !string.IsNullOrWhiteSpace(Username)&&!string.IsNullOrWhiteSpace(Password)&&MailAddress.TryCreate(From,out _)&&
        !string.IsNullOrWhiteSpace(StoreOrigin)&&StoreSettingsRules.Origin(StoreOrigin);
}
public sealed record EmailTemplateDefinition(string Subject,string Body,string[] Variables);
public static class EmailTemplates
{
    public static readonly IReadOnlyDictionary<string,EmailTemplateDefinition> Definitions=new Dictionary<string,EmailTemplateDefinition>(StringComparer.Ordinal)
    {
        ["WELCOME"]=new("Welcome to ELVORYSA","Hello {{FirstName}}, welcome to ELVORYSA. Explore your account: {{Link}}",["FirstName","Link"]),
        ["ORDER_CONFIRMED"]=new("Order {{OrderNumber}} received","Hello {{FirstName}}, your order {{OrderNumber}} was received. Review your current order and payment status: {{Link}}",["FirstName","OrderNumber","Link"]),
        ["PAYMENT_CONFIRMED"]=new("Payment received for {{OrderNumber}}","Hello {{FirstName}}, we received INR {{Amount}} for order {{OrderNumber}}. {{Link}}",["FirstName","OrderNumber","Amount","Link"]),
        ["INVOICE_ISSUED"]=new("Invoice {{InvoiceNumber}}","Hello {{FirstName}}, your invoice {{InvoiceNumber}} for order {{OrderNumber}} is attached. {{Link}}",["FirstName","OrderNumber","InvoiceNumber","Link"]),
        ["ORDER_SHIPPED"]=new("Order {{OrderNumber}} shipped","Hello {{FirstName}}, your order {{OrderNumber}} has shipped. Tracking: {{TrackingNumber}}. {{Link}}",["FirstName","OrderNumber","TrackingNumber","Link"]),
        ["ORDER_DELIVERED"]=new("Order {{OrderNumber}} delivered","Hello {{FirstName}}, your order {{OrderNumber}} was marked delivered. {{Link}}",["FirstName","OrderNumber","Link"]),
        ["RETURN_UPDATED"]=new("Return {{ReturnNumber}} updated","Hello {{FirstName}}, return {{ReturnNumber}} for order {{OrderNumber}} is now {{Status}}. {{Link}}",["FirstName","OrderNumber","ReturnNumber","Status","Link"]),
        ["REFUND_CONFIRMED"]=new("Refund processed for {{OrderNumber}}","Hello {{FirstName}}, a refund of INR {{Amount}} for {{OrderNumber}} has been processed. {{Link}}",["FirstName","OrderNumber","Amount","Link"]),
        ["CART_REMINDER"]=new("Your ELVORYSA shopping bag","Hello {{FirstName}}, you left items in your shopping bag. Review your bag or turn off reminders here: {{Link}}",["FirstName","Link"])
    };
    public static bool Supported(string code,string? subject,string body)
    {
        return Definitions.TryGetValue(code,out var definition)&&!string.IsNullOrWhiteSpace(subject)&&
            StoreSettingsRules.ValidTemplate(subject)&&StoreSettingsRules.ValidTemplate(body)&&
            StoreSettingsRules.Variables(subject+" "+body).All(v=>definition.Variables.Contains(v));
    }
    public static IReadOnlyList<EmailTemplatePreset> Presets() => Definitions.Select(x=>new EmailTemplatePreset(x.Key,x.Value.Subject,x.Value.Body,x.Value.Variables)).ToArray();

    public static RenderedEmailTemplate RenderMail(string code,string subject,string body,IReadOnlyDictionary<string,string> values)
    {
        if(subject.Length>250||body.Length>16000||string.IsNullOrWhiteSpace(body)||subject.Any(char.IsControl)||!Supported(code,subject,body))
            throw new CatalogException("Choose a supported email template and use only its listed variables.");
        var renderedSubject=Render(subject,values);
        var renderedBody=Render(body,values);
        if(code=="CART_REMINDER")renderedBody+="\n\nManage or disable reminders: "+values["Link"];
        if(string.IsNullOrWhiteSpace(renderedSubject)||renderedSubject.Length>500||renderedSubject.Any(char.IsControl)||renderedBody.Length>24000)
            throw new CatalogException("The rendered email contains an invalid subject or is too long.");
        return new(renderedSubject,renderedBody);
    }

    public static RenderedEmailTemplate Preview(EmailTemplateTestInput input)
    {
        var view=new Dictionary<string,string>(StringComparer.Ordinal)
        {
            ["FirstName"]="Sample Customer", ["OrderNumber"]="EL-TEST-1001", ["Amount"]="899.00",
            ["InvoiceNumber"]="TEST-INV-1001", ["TrackingNumber"]="TEST-AWB-1234", ["ReturnNumber"]="TEST-RET-1001",
            ["Status"]="Approved", ["Link"]="https://example.invalid/elvorysa-preview"
        };
        return RenderMail(input.Code,input.Subject??"",input.Body??"",view);
    }

    public static string Render(string template,IReadOnlyDictionary<string,string> values)
        =>Regex.Replace(template,@"\{\{([A-Za-z][A-Za-z0-9_]{0,49})\}\}",m=>values.TryGetValue(m.Groups[1].Value,out var value)?value:throw new InvalidOperationException("Missing template variable."));
}
public interface IEmailNotificationAdmin
{
    Task<EmailDeliveryOverview> Logs(int page,CancellationToken ct);
    Task<bool> SendTest(Guid actor,EmailTemplateTestInput input,CancellationToken ct);
    Task<CartReminderPreference> Preference(Guid userId,CancellationToken ct);
    Task<CartReminderPreference> SavePreference(Guid userId,bool enabled,CancellationToken ct);
}
public sealed record EmailTemplatePresetsQuery():IRequest<IReadOnlyList<EmailTemplatePreset>>;
public sealed record EmailTemplatePreviewQuery(EmailTemplateTestInput Input):IRequest<RenderedEmailTemplate>;
public sealed record SendTestEmailCommand(Guid Actor,EmailTemplateTestInput Input):IRequest<bool>;
public sealed record EmailDeliveryLogsQuery(int Page):IRequest<EmailDeliveryOverview>;
public sealed record CartReminderPreferenceQuery(Guid Actor):IRequest<CartReminderPreference>;
public sealed record SaveCartReminderPreferenceCommand(Guid Actor,bool Enabled):IRequest<CartReminderPreference>;
public sealed class EmailNotificationHandlers(IEmailNotificationAdmin service):
    IRequestHandler<EmailTemplatePresetsQuery,IReadOnlyList<EmailTemplatePreset>>,
    IRequestHandler<EmailTemplatePreviewQuery,RenderedEmailTemplate>,
    IRequestHandler<SendTestEmailCommand,bool>,
    IRequestHandler<EmailDeliveryLogsQuery,EmailDeliveryOverview>,
    IRequestHandler<CartReminderPreferenceQuery,CartReminderPreference>,
    IRequestHandler<SaveCartReminderPreferenceCommand,CartReminderPreference>
{
    public Task<IReadOnlyList<EmailTemplatePreset>> Handle(EmailTemplatePresetsQuery x,CancellationToken ct)=>Task.FromResult(EmailTemplates.Presets());
    public Task<RenderedEmailTemplate> Handle(EmailTemplatePreviewQuery x,CancellationToken ct)=>Task.FromResult(EmailTemplates.Preview(x.Input));
    public Task<bool> Handle(SendTestEmailCommand x,CancellationToken ct)=>service.SendTest(x.Actor,x.Input,ct);
    public Task<EmailDeliveryOverview> Handle(EmailDeliveryLogsQuery x,CancellationToken ct)=>service.Logs(x.Page,ct);
    public Task<CartReminderPreference> Handle(CartReminderPreferenceQuery x,CancellationToken ct)=>service.Preference(x.Actor,ct);
    public Task<CartReminderPreference> Handle(SaveCartReminderPreferenceCommand x,CancellationToken ct)=>service.SavePreference(x.Actor,x.Enabled,ct);
}
