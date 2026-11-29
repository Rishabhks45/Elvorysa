using Elvorysa.Application.Settings;
using Elvorysa.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Elvorysa.Api.Controllers;
[Authorize(Policy=AuthPolicies.AdminOnly)]
[Route("api/v1/admin/store-settings")]
public sealed class StoreSettingsController(ISender sender):ApiControllerBase
{
    [HttpGet("business")]
    public async Task<ActionResult<ApiResponse<BusinessSettingsInput>>> Business(CancellationToken ct)=>ApiOk(await sender.Send(new BusinessSettingsQuery(),ct));
    [HttpPut("business")]
    public async Task<ActionResult<ApiResponse<BusinessSettingsInput>>> SaveBusiness([FromBody] BusinessSettingsInput input,CancellationToken ct)
    {await ValidateAsync(input,ct);return ApiOk(await sender.Send(new SaveBusinessSettingsCommand(input,Actor),ct));}
    [HttpGet("seo")]
    public async Task<ActionResult<ApiResponse<SeoSettingsInput>>> Seo(CancellationToken ct)=>ApiOk(await sender.Send(new SeoSettingsQuery(),ct));
    [HttpPut("seo")]
    public async Task<ActionResult<ApiResponse<SeoSettingsInput>>> SaveSeo([FromBody] SeoSettingsInput input,CancellationToken ct)
    {await ValidateAsync(input,ct);return ApiOk(await sender.Send(new SaveSeoSettingsCommand(input,Actor),ct));}
    [HttpGet("templates")]
    public async Task<ActionResult<ApiResponse<PageResult<NotificationTemplateDto>>>> Templates(string? q,int page=1,int pageSize=24,CancellationToken ct=default)
    {var s=new NotificationTemplateSearch(q,page,pageSize);await ValidateAsync(s,ct);return ApiOk(await sender.Send(new NotificationTemplatesQuery(s),ct));}
    [HttpPost("templates")]
    [HttpPut("templates/{id:guid}")]
    public async Task<ActionResult<ApiResponse<NotificationTemplateDto>>> SaveTemplate([FromRoute] Guid? id,[FromBody]NotificationTemplateInput input,CancellationToken ct)
    {await ValidateAsync(input,ct);return ApiOk(await sender.Send(new SaveNotificationTemplateCommand(id,input,Actor),ct));}
    [HttpDelete("templates/{id:guid}")]
    public async Task<IActionResult> Archive(Guid id,CancellationToken ct)
    {await sender.Send(new ArchiveNotificationTemplateCommand(id,Actor),ct);return NoContent();}
}
[AllowAnonymous]
[Route("api/v1/store-settings")]
public sealed class PublicStoreSettingsController(ISender sender):ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PublicStoreSettings>>> Get(CancellationToken ct)=>ApiOk(await sender.Send(new PublicStoreSettingsQuery(),ct));
}
