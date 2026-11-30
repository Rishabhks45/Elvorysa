using Elvorysa.Application.Content;
using Elvorysa.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Elvorysa.Api.Controllers;

[Authorize(Policy=AuthPolicies.AdminOnly)]
[Route("api/v1/admin/cms")]
public sealed class CmsController(ISender sender):ApiControllerBase
{
    private async Task<CmsSearch> Search(string? q,int page,int size,CancellationToken ct)
    {var s=new CmsSearch(q,page,size);await ValidateAsync(s,ct);return s;}
    [HttpGet("media")]
    public async Task<ActionResult<ApiResponse<PageResult<CmsMediaDto>>>> Media(string? q,int page=1,int pageSize=24,CancellationToken ct=default)=>ApiOk(await sender.Send(new CmsMediaQuery(await Search(q,page,pageSize,ct)),ct));
    [HttpGet("product-gallery")]
    public async Task<ActionResult<ApiResponse<PageResult<CmsMediaDto>>>> ProductGallery(string? q,int page=1,int pageSize=24,CancellationToken ct=default)=>ApiOk(await sender.Send(new CmsProductGalleryQuery(await Search(q,page,pageSize,ct)),ct));
    [HttpPost("media")]
    [RequestSizeLimit(4*1024*1024)]
    public async Task<ActionResult<ApiResponse<CmsMediaDto>>> Upload([FromBody] CmsMediaUpload input,CancellationToken ct)
    {await ValidateAsync(input,ct);return ApiOk(await sender.Send(new CmsUploadCommand(input,Actor),ct));}
    [HttpGet("banners")]
    public async Task<ActionResult<ApiResponse<PageResult<CmsBannerDto>>>> Banners(string? q,int page=1,int pageSize=24,CancellationToken ct=default)=>ApiOk(await sender.Send(new CmsBannersQuery(await Search(q,page,pageSize,ct)),ct));
    [HttpPost("banners")]
    [HttpPut("banners/{id:guid}")]
    public async Task<ActionResult<ApiResponse<CmsBannerDto>>> SaveBanner(Guid? id,[FromBody] CmsBannerInput input,CancellationToken ct)
    {await ValidateAsync(input,ct);return ApiOk(await sender.Send(new CmsSaveBannerCommand(id,input,Actor),ct));}
    [HttpGet("collections")]
    public async Task<ActionResult<ApiResponse<PageResult<CmsCollectionDto>>>> Collections(string? q,int page=1,int pageSize=24,CancellationToken ct=default)=>ApiOk(await sender.Send(new CmsCollectionsQuery(await Search(q,page,pageSize,ct)),ct));
    [HttpPost("collections")]
    [HttpPut("collections/{id:guid}")]
    public async Task<ActionResult<ApiResponse<CmsCollectionDto>>> SaveCollection(Guid? id,[FromBody] CmsCollectionInput input,CancellationToken ct)
    {await ValidateAsync(input,ct);return ApiOk(await sender.Send(new CmsSaveCollectionCommand(id,input,Actor),ct));}
    [HttpGet("sections")]
    public async Task<ActionResult<ApiResponse<PageResult<CmsSectionDto>>>> Sections(string? q,int page=1,int pageSize=24,CancellationToken ct=default)=>ApiOk(await sender.Send(new CmsSectionsQuery(await Search(q,page,pageSize,ct)),ct));
    [HttpPost("sections")]
    [HttpPut("sections/{id:guid}")]
    public async Task<ActionResult<ApiResponse<CmsSectionDto>>> SaveSection(Guid? id,[FromBody] CmsSectionInput input,CancellationToken ct)
    {await ValidateAsync(input,ct);return ApiOk(await sender.Send(new CmsSaveSectionCommand(id,input,Actor),ct));}
    [HttpGet("options/{kind}")]
    public async Task<ActionResult<ApiResponse<PageResult<CmsOption>>>> Options(string kind,string? q,int page=1,int pageSize=24,CancellationToken ct=default)=>ApiOk(await sender.Send(new CmsOptionsQuery(kind,await Search(q,page,pageSize,ct)),ct));
    [HttpPost("options/{kind}")]
    public async Task<ActionResult<ApiResponse<CmsOption[]>>> SelectedOptions(string kind,[FromBody] CmsOptionLookup input,CancellationToken ct)
    {
        if(!CmsSectionTypes.IsSupported(kind)||!CmsRules.Items(input.ItemIds,100))
            return ApiError(400,"Choose up to 100 distinct valid item IDs and a supported section type.");
        return ApiOk(await sender.Send(new CmsSelectedOptionsQuery(kind,input.ItemIds),ct));
    }
    [HttpDelete("{kind}/{id:guid}")]
    public async Task<IActionResult> Archive(string kind,Guid id,CancellationToken ct)
    {await sender.Send(new CmsDeleteCommand(kind,id,Actor),ct);return NoContent();}
}

[AllowAnonymous]
[Route("api/v1/cms")]
public sealed class PublicCmsController(ISender sender):ApiControllerBase
{
    [HttpGet("homepage")]
    public async Task<ActionResult<ApiResponse<CmsHomepage>>> Homepage(CancellationToken ct)=>ApiOk(await sender.Send(new CmsHomepageQuery(),ct));
    [HttpGet("collections")]
    public async Task<ActionResult<ApiResponse<PageResult<CmsOption>>>> Collections(string? q,int page=1,int pageSize=24,CancellationToken ct=default)
    {var s=new CmsSearch(q,page,pageSize);await ValidateAsync(s,ct);return ApiOk(await sender.Send(new CmsPublicCollectionsQuery(s),ct));}
    [HttpGet("collections/{slug}")]
    public async Task<ActionResult<ApiResponse<CmsPublicCollection>>> Collection(string slug,CancellationToken ct)=>ApiOk(await sender.Send(new CmsPublicCollectionQuery(slug),ct));
}
