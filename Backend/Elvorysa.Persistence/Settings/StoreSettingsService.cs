using System.Text.Json;
using Elvorysa.Application.Settings;
using Elvorysa.Application.Catalog;
using Elvorysa.Contracts;
using Elvorysa.Domain.Settings;
using Elvorysa.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Elvorysa.Persistence.Settings;
public sealed class StoreSettingsService(ElvorysaDbContext db,TimeProvider clock):IStoreSettingsService
{
    private DateTimeOffset Now=>clock.GetUtcNow();
    private const string Group="Store";
    private async Task<IDbContextTransaction> Lock(CancellationToken ct)
    {
        var tx=await db.Database.BeginTransactionAsync(ct);
        try{await Elvorysa.Persistence.Inventory.StockWriteLock.AcquireAsync(db,ct);return tx;}
        catch{await tx.DisposeAsync();throw;}
    }
    private void Audit(Guid actor,Guid id,string entity,string action)=>db.UserActivityLogs.Add(new UserActivityLog{UserId=actor,EntityId=id,EntityName=entity,Action=action,CreatedAt=Now});
    private async Task<T> Read<T>(string key,CancellationToken ct) where T:class,new()
    {
        var raw=await db.Settings.AsNoTracking().Where(x=>x.Group==Group&&x.Key==key).Select(x=>x.ValueJson).SingleOrDefaultAsync(ct);
        return raw is null?new T():JsonSerializer.Deserialize<T>(raw)??throw new CatalogException("Invalid stored settings.",500);
    }
    private async Task<T> Save<T>(string key,T input,Guid actor,CancellationToken ct)
    {
        await using var tx=await Lock(ct);
        var row=await db.Settings.SingleOrDefaultAsync(x=>x.Group==Group&&x.Key==key,ct);
        if(row is null){row=new Setting{Group=Group,Key=key,CreatedAt=Now};db.Settings.Add(row);}
        row.ValueJson=JsonSerializer.Serialize(input);row.UpdatedBy=actor;row.UpdatedAt=Now;
        Audit(actor,row.Id,"Setting",key+"Updated");
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return input;
    }
    public Task<BusinessSettingsInput> Business(CancellationToken ct)=>Read<BusinessSettingsInput>("BusinessProfile",ct);
    public Task<SeoSettingsInput> Seo(CancellationToken ct)=>Read<SeoSettingsInput>("SeoProfile",ct);
    public Task<BusinessSettingsInput> SaveBusiness(BusinessSettingsInput input,Guid actor,CancellationToken ct)
    {
        input.LegalName=input.LegalName.Trim();input.TradeName=input.TradeName.Trim();input.Address=input.Address.Trim();input.City=input.City.Trim();
        input.Gstin=string.IsNullOrWhiteSpace(input.Gstin)?null:input.Gstin.Trim().ToUpperInvariant();
        input.SupportEmail=string.IsNullOrWhiteSpace(input.SupportEmail)?null:input.SupportEmail.Trim();
        input.SupportPhone=string.IsNullOrWhiteSpace(input.SupportPhone)?null:input.SupportPhone.Trim();
        return Save("BusinessProfile",input,actor,ct);
    }
    public Task<SeoSettingsInput> SaveSeo(SeoSettingsInput input,Guid actor,CancellationToken ct)
    {
        input.HomeTitle=input.HomeTitle.Trim();input.Description=input.Description.Trim();
        input.CanonicalOrigin=string.IsNullOrWhiteSpace(input.CanonicalOrigin)?null:new Uri(input.CanonicalOrigin).GetLeftPart(UriPartial.Authority);
        return Save("SeoProfile",input,actor,ct);
    }
    public async Task<PublicStoreSettings> Public(CancellationToken ct)
    {
        var business=await Business(ct);var seo=await Seo(ct);
        return new(business.TradeName,business.SupportEmail,business.SupportPhone,seo,business.PoliciesApproved&&!string.IsNullOrWhiteSpace(business.PrivacyPolicy)&&!string.IsNullOrWhiteSpace(business.TermsPolicy)&&!string.IsNullOrWhiteSpace(business.ReturnPolicy)?new PublishedStorePolicies(business.PrivacyPolicy,business.TermsPolicy,business.ReturnPolicy):null);
    }
    private static NotificationTemplateDto Dto(NotificationTemplate x)=>new(x.Id,x.Code,x.Channel,x.Subject,x.Body,
        StoreSettingsRules.Variables(x.Subject+" "+x.Body),x.IsActive);
    public async Task<PageResult<NotificationTemplateDto>> Templates(NotificationTemplateSearch s,CancellationToken ct)
    {
        var term=s.Query?.Trim().ToUpperInvariant()??"";
        var q=db.NotificationTemplates.AsNoTracking().Where(x=>term==""||x.Code.ToUpper().Contains(term)||x.Channel.ToUpper().Contains(term));
        var count=await q.CountAsync(ct);
        var rows=await q.OrderBy(x=>x.Code).ThenBy(x=>x.Channel).ThenBy(x=>x.Id).Skip((s.Page-1)*s.PageSize).Take(s.PageSize).ToListAsync(ct);
        return new(rows.Select(Dto).ToArray(),count,s.Page,s.PageSize);
    }
    public async Task<NotificationTemplateDto> SaveTemplate(Guid? id,NotificationTemplateInput input,Guid actor,CancellationToken ct)
    {
        await using var tx=await Lock(ct);
        if(await db.NotificationTemplates.IgnoreQueryFilters().AnyAsync(x=>x.Code==input.Code&&x.Channel==input.Channel&&x.Id!=id,ct))
            throw new CatalogException("Template code and channel already exist.",409);
        var row=id.HasValue?await db.NotificationTemplates.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new CatalogException("Template not found.",404):new NotificationTemplate{CreatedBy=actor,CreatedAt=Now};
        if(input.IsActive&&(input.Channel!="Email"||!EmailTemplates.Supported(input.Code,input.Subject,input.Body)))throw new CatalogException("Only supported email event codes and their allowed variables can be activated.");
        if(row.IsActive&&(row.Code!=input.Code||row.Channel!=input.Channel))throw new CatalogException("Deactivate a template before changing its event code or channel.",409);
        if(!id.HasValue)db.NotificationTemplates.Add(row);
        row.Code=input.Code;row.Channel=input.Channel;row.Subject=string.IsNullOrWhiteSpace(input.Subject)?null:input.Subject.Trim();
        row.Body=input.Body;row.VariablesJson=JsonSerializer.Serialize(StoreSettingsRules.Variables(row.Subject+" "+row.Body));
        row.IsActive=input.IsActive;row.UpdatedBy=actor;row.UpdatedAt=Now;
        Audit(actor,row.Id,"NotificationTemplate",id.HasValue?"TemplateUpdated":"TemplateCreated");
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return Dto(row);
    }
    public async Task ArchiveTemplate(Guid id,Guid actor,CancellationToken ct)
    {
        await using var tx=await Lock(ct);
        var row=await db.NotificationTemplates.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new CatalogException("Template not found.",404);
        if(row.IsActive)throw new CatalogException("Active templates cannot be archived.",409);
        row.IsDeleted=true;row.UpdatedBy=actor;row.UpdatedAt=Now;
        Audit(actor,id,"NotificationTemplate","TemplateDraftArchived");
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
    }
}
