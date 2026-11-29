using Elvorysa.Contracts;
using FluentValidation;
using MediatR;
using System.Text.RegularExpressions;

namespace Elvorysa.Application.Settings;
public interface IStoreSettingsService
{
    Task<BusinessSettingsInput> Business(CancellationToken ct);
    Task<BusinessSettingsInput> SaveBusiness(BusinessSettingsInput input,Guid actor,CancellationToken ct);
    Task<SeoSettingsInput> Seo(CancellationToken ct);
    Task<SeoSettingsInput> SaveSeo(SeoSettingsInput input,Guid actor,CancellationToken ct);
    Task<PublicStoreSettings> Public(CancellationToken ct);
    Task<PageResult<NotificationTemplateDto>> Templates(NotificationTemplateSearch search,CancellationToken ct);
    Task<NotificationTemplateDto> SaveTemplate(Guid? id,NotificationTemplateInput input,Guid actor,CancellationToken ct);
    Task ArchiveTemplate(Guid id,Guid actor,CancellationToken ct);
}
public sealed record BusinessSettingsQuery:IRequest<BusinessSettingsInput>;
public sealed record SaveBusinessSettingsCommand(BusinessSettingsInput Input,Guid Actor):IRequest<BusinessSettingsInput>;
public sealed record SeoSettingsQuery:IRequest<SeoSettingsInput>;
public sealed record SaveSeoSettingsCommand(SeoSettingsInput Input,Guid Actor):IRequest<SeoSettingsInput>;
public sealed record PublicStoreSettingsQuery:IRequest<PublicStoreSettings>;
public sealed record NotificationTemplatesQuery(NotificationTemplateSearch Search):IRequest<PageResult<NotificationTemplateDto>>;
public sealed record SaveNotificationTemplateCommand(Guid? Id,NotificationTemplateInput Input,Guid Actor):IRequest<NotificationTemplateDto>;
public sealed record ArchiveNotificationTemplateCommand(Guid Id,Guid Actor):IRequest;
public sealed class StoreSettingsHandlers(IStoreSettingsService s):
    IRequestHandler<BusinessSettingsQuery,BusinessSettingsInput>,IRequestHandler<SaveBusinessSettingsCommand,BusinessSettingsInput>,
    IRequestHandler<SeoSettingsQuery,SeoSettingsInput>,IRequestHandler<SaveSeoSettingsCommand,SeoSettingsInput>,
    IRequestHandler<PublicStoreSettingsQuery,PublicStoreSettings>,IRequestHandler<NotificationTemplatesQuery,PageResult<NotificationTemplateDto>>,
    IRequestHandler<SaveNotificationTemplateCommand,NotificationTemplateDto>,IRequestHandler<ArchiveNotificationTemplateCommand>
{
    public Task<BusinessSettingsInput> Handle(BusinessSettingsQuery x,CancellationToken ct)=>s.Business(ct);
    public Task<BusinessSettingsInput> Handle(SaveBusinessSettingsCommand x,CancellationToken ct)=>s.SaveBusiness(x.Input,x.Actor,ct);
    public Task<SeoSettingsInput> Handle(SeoSettingsQuery x,CancellationToken ct)=>s.Seo(ct);
    public Task<SeoSettingsInput> Handle(SaveSeoSettingsCommand x,CancellationToken ct)=>s.SaveSeo(x.Input,x.Actor,ct);
    public Task<PublicStoreSettings> Handle(PublicStoreSettingsQuery x,CancellationToken ct)=>s.Public(ct);
    public Task<PageResult<NotificationTemplateDto>> Handle(NotificationTemplatesQuery x,CancellationToken ct)=>s.Templates(x.Search,ct);
    public Task<NotificationTemplateDto> Handle(SaveNotificationTemplateCommand x,CancellationToken ct)=>s.SaveTemplate(x.Id,x.Input,x.Actor,ct);
    public Task Handle(ArchiveNotificationTemplateCommand x,CancellationToken ct)=>s.ArchiveTemplate(x.Id,x.Actor,ct);
}
public static class StoreSettingsRules
{
    public static bool GstinShape(string? gstin,string? state)
    {
        if(string.IsNullOrWhiteSpace(gstin))return true;
        var value=gstin.Trim().ToUpperInvariant();
        if(!Regex.IsMatch(value,@"^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z][1-9A-Z]Z[0-9A-Z]$")||!value.StartsWith(state??"",StringComparison.Ordinal)||state?.Length!=2)return false;
        const string alphabet="0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        var sum=0;var factor=2;
        for(int i=13;i>=0;i--){var n=alphabet.IndexOf(value[i])*factor;sum+=n/36+n%36;factor=3-factor;}
        return value[14]==alphabet[(36-sum%36)%36];
    }
    public static bool Origin(string? value)=>string.IsNullOrWhiteSpace(value)||(Uri.TryCreate(value,UriKind.Absolute,out var uri)&&uri.Scheme==Uri.UriSchemeHttps&&uri.HostNameType==UriHostNameType.Dns&&uri.IsDefaultPort&&uri.UserInfo==""&&uri.AbsolutePath=="/"&&uri.Query==""&&uri.Fragment=="");
    public static string[] Variables(string? text)=>Regex.Matches(text??"",@"\{\{([A-Za-z][A-Za-z0-9_]{0,49})\}\}").Select(m=>m.Groups[1].Value).Distinct(StringComparer.Ordinal).OrderBy(x=>x).ToArray();
    public static bool ValidTemplate(string? text)
    {
        var remainder=Regex.Replace(text??"",@"\{\{[A-Za-z][A-Za-z0-9_]{0,49}\}\}","");
        return !remainder.Contains("{{")&&!remainder.Contains("}}");
    }
}
public sealed class BusinessSettingsValidator:AbstractValidator<BusinessSettingsInput>
{
    public BusinessSettingsValidator()
    {
        RuleFor(x=>x.LegalName).NotEmpty().MaximumLength(200);
        RuleFor(x=>x.TradeName).NotEmpty().MaximumLength(160);
        RuleFor(x=>x.Address).NotEmpty().MaximumLength(500);
        RuleFor(x=>x.City).NotEmpty().MaximumLength(100);
        RuleFor(x=>x.StateCode).NotEmpty().Matches("^[0-9]{2}$").Must(x=>int.TryParse(x,out var n)&&n is >=1 and <=38);
        RuleFor(x=>x.PostalCode).NotEmpty().Matches("^[1-9][0-9]{5}$");
        RuleFor(x=>x.Gstin).MaximumLength(15);
        RuleFor(x=>x).Must(x=>StoreSettingsRules.GstinShape(x.Gstin,x.StateCode)).WithMessage("GSTIN format, checksum or state code is invalid.");
        RuleFor(x=>x.SupportEmail).MaximumLength(254).EmailAddress().When(x=>!string.IsNullOrWhiteSpace(x.SupportEmail));
        RuleFor(x=>x.SupportPhone).MaximumLength(20).Matches(@"^\+?[0-9]{10,15}$").When(x=>!string.IsNullOrWhiteSpace(x.SupportPhone));
        RuleFor(x=>x.PrivacyPolicy).MaximumLength(32000);
        RuleFor(x=>x.TermsPolicy).MaximumLength(32000);
        RuleFor(x=>x.ReturnPolicy).MaximumLength(32000);
        RuleFor(x=>x).Must(x=>!x.PoliciesApproved||(!string.IsNullOrWhiteSpace(x.PrivacyPolicy)&&!string.IsNullOrWhiteSpace(x.TermsPolicy)&&!string.IsNullOrWhiteSpace(x.ReturnPolicy))).WithMessage("All three approved policy documents are required to publish.");
        RuleFor(x=>x.ReturnWindowDays).Must(x=>!x.HasValue||x.Value is >=1 and <=365).WithMessage("Return window must be 1–365 days or unset.");
        RuleFor(x=>x.InvoicePrefix).NotEmpty().Matches("^[A-Z0-9]{1,5}$").WithMessage("Use 1–5 uppercase letters or digits.");
    }
}
public sealed class SeoSettingsValidator:AbstractValidator<SeoSettingsInput>
{
    public SeoSettingsValidator(){RuleFor(x=>x.HomeTitle).NotEmpty().MaximumLength(120);RuleFor(x=>x.Description).NotNull().MaximumLength(320);RuleFor(x=>x.CanonicalOrigin).MaximumLength(250).Must(StoreSettingsRules.Origin).WithMessage("Use a HTTPS origin without path, query or credentials.");}
}
public sealed class NotificationTemplateSearchValidator:AbstractValidator<NotificationTemplateSearch>
{
    public NotificationTemplateSearchValidator(){RuleFor(x=>x.Query).MaximumLength(200);RuleFor(x=>x.Page).InclusiveBetween(1,10000);RuleFor(x=>x.PageSize).InclusiveBetween(1,100);}
}
public sealed class NotificationTemplateValidator:AbstractValidator<NotificationTemplateInput>
{
    public NotificationTemplateValidator(){RuleFor(x=>x.Code).NotEmpty().MaximumLength(100).Matches("^[A-Z][A-Z0-9_]*$");RuleFor(x=>x.Channel).Must(x=>x is "Email" or "Sms" or "Push" or "InApp");RuleFor(x=>x.Subject).NotEmpty().When(x=>x.Channel=="Email");RuleFor(x=>x.Subject).MaximumLength(250).Must(x=>x==null||(!x.Contains('\r')&&!x.Contains('\n'))).Must(StoreSettingsRules.ValidTemplate);RuleFor(x=>x.Body).NotEmpty().MaximumLength(16000).Must(StoreSettingsRules.ValidTemplate);}
}
