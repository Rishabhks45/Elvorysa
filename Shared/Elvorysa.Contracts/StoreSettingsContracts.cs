namespace Elvorysa.Contracts;

public sealed class BusinessSettingsInput
{
    public string LegalName {get;set;}="";
    public string TradeName {get;set;}="ELVORYSA";
    public string Address {get;set;}="";
    public string City {get;set;}="";
    public string StateCode {get;set;}="";
    public string PostalCode {get;set;}="";
    public string? Gstin {get;set;}
    public string? SupportEmail {get;set;}
    public string? SupportPhone {get;set;}
    public string InvoicePrefix {get;set;}="ELV";
    public string? PrivacyPolicy {get;set;}
    public string? TermsPolicy {get;set;}
    public string? ReturnPolicy {get;set;}
    public bool PoliciesApproved {get;set;}
    public int? ReturnWindowDays {get;set;}
    public bool ShippingGstInclusiveApproved {get;set;}
}
public sealed class SeoSettingsInput
{
    public string HomeTitle {get;set;}="ELVORYSA | Discover your beauty";
    public string Description {get;set;}="";
    public string? CanonicalOrigin {get;set;}
    public bool NoIndex {get;set;}=false;
}
public sealed record PublicStoreSettings(string TradeName,string? SupportEmail,string? SupportPhone,SeoSettingsInput Seo,PublishedStorePolicies? Policies=null);
public sealed record PublishedStorePolicies(string Privacy,string Terms,string Returns);
public sealed record NotificationTemplateSearch(string? Query=null,int Page=1,int PageSize=24);
public sealed record NotificationTemplateDto(Guid Id,string Code,string Channel,string? Subject,string Body,string[] Variables,bool IsActive);
public sealed class NotificationTemplateInput
{
    public string Code {get;set;}="";
    public string Channel {get;set;}="Email";
    public string? Subject {get;set;}
    public string Body {get;set;}="";
    public bool IsActive {get;set;}
}
