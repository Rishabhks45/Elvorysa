using System.Security.Claims;
using Elvorysa.Application.Catalog;
using Elvorysa.Contracts;
using FluentValidation;
using MediatR;

namespace Elvorysa.Api.Catalog;

public static class CatalogEndpoints
{
    private static Guid Actor(ClaimsPrincipal p) => Guid.Parse(p.FindFirst("sub")!.Value);
    private static bool CanChangeCost(ClaimsPrincipal p) => p.IsInRole(nameof(UserRole.Admin));

    // Translate expected business errors without exposing PostgreSQL internals.
    private sealed class CatalogErrors : IEndpointFilter
    {
        public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
        {
            try { return await next(context); }
            catch (CatalogException error) { return Results.Problem(detail: error.Message, statusCode: error.Status); }
        }
    }

    public static RouteGroupBuilder MapCatalogManagement(this RouteGroupBuilder api)
    {
        var admin = api.MapGroup("/admin/catalog").WithTags("Catalog management").RequireAuthorization(AuthPolicies.StaffOnly).AddEndpointFilter(new CatalogErrors());
        admin.MapGet("/categories", (ISender sender, CancellationToken ct) => sender.Send(new ListCategoriesQuery(), ct));
        admin.MapPost("/categories", async (CategoryInput input, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
            Results.Ok(new CatalogSaved(await sender.Send(new SaveCategoryCommand(null, input, Actor(user)), ct))));
        admin.MapPut("/categories/{id:guid}", async (Guid id, CategoryInput input, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
            Results.Ok(new CatalogSaved(await sender.Send(new SaveCategoryCommand(id, input, Actor(user)), ct))));
        admin.MapDelete("/categories/{id:guid}", async (Guid id, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new ArchiveCategoryCommand(id, Actor(user)), ct);
            return Results.NoContent();
        });

        admin.MapGet("/brands", (ISender sender, CancellationToken ct) => sender.Send(new ListBrandsQuery(), ct));
        admin.MapPost("/brands", async (BrandInput input, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
            Results.Ok(new CatalogSaved(await sender.Send(new SaveBrandCommand(null, input, Actor(user)), ct))));
        admin.MapPut("/brands/{id:guid}", async (Guid id, BrandInput input, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
            Results.Ok(new CatalogSaved(await sender.Send(new SaveBrandCommand(id, input, Actor(user)), ct))));
        admin.MapDelete("/brands/{id:guid}", async (Guid id, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new ArchiveBrandCommand(id, Actor(user)), ct);
            return Results.NoContent();
        });

        admin.MapGet("/attributes", (ISender sender, CancellationToken ct) => sender.Send(new ListAttributesQuery(), ct));
        admin.MapPost("/attributes", async (AttributeInput input, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
            Results.Ok(new CatalogSaved(await sender.Send(new SaveAttributeCommand(null, input, Actor(user)), ct))));
        admin.MapPut("/attributes/{id:guid}", async (Guid id, AttributeInput input, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
            Results.Ok(new CatalogSaved(await sender.Send(new SaveAttributeCommand(id, input, Actor(user)), ct))));
        admin.MapDelete("/attributes/{id:guid}", async (Guid id, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new ArchiveAttributeCommand(id, Actor(user)), ct);
            return Results.NoContent();
        });

        admin.MapGet("/attribute-values", (ISender sender, CancellationToken ct) => sender.Send(new ListAttributeValuesQuery(), ct));
        admin.MapPost("/attribute-values", async (AttributeValueInput input, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
            Results.Ok(new CatalogSaved(await sender.Send(new SaveAttributeValueCommand(null, input, Actor(user)), ct))));
        admin.MapPut("/attribute-values/{id:guid}", async (Guid id, AttributeValueInput input, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
            Results.Ok(new CatalogSaved(await sender.Send(new SaveAttributeValueCommand(id, input, Actor(user)), ct))));
        admin.MapDelete("/attribute-values/{id:guid}", async (Guid id, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new ArchiveAttributeValueCommand(id, Actor(user)), ct);
            return Results.NoContent();
        });

        admin.MapGet("/category-attributes", (ISender sender, CancellationToken ct) => sender.Send(new ListCategoryAttributesQuery(), ct));
        admin.MapPost("/category-attributes", async (CategoryAttributeInput input, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
            Results.Ok(new CatalogSaved(await sender.Send(new SaveCategoryAttributeCommand(null, input, Actor(user)), ct))));
        admin.MapPut("/category-attributes/{id:guid}", async (Guid id, CategoryAttributeInput input, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
            Results.Ok(new CatalogSaved(await sender.Send(new SaveCategoryAttributeCommand(id, input, Actor(user)), ct))));
        admin.MapDelete("/category-attributes/{id:guid}", async (Guid id, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new ArchiveCategoryAttributeCommand(id, Actor(user)), ct);
            return Results.NoContent();
        });
        admin.MapGet("/categories/{id:guid}/effective-attributes", (Guid id, ISender sender, CancellationToken ct) =>
            sender.Send(new EffectiveAttributesQuery(id), ct));
        admin.MapPost("/categories/{id:guid}/generate-variants", (Guid id, GenerateVariantsRequest input, ISender sender, CancellationToken ct) =>
            sender.Send(new GenerateVariantsQuery(id, input), ct));

        admin.MapGet("/products", async (string? q, Guid? brandId, Guid? categoryId, CatalogProductStatus? status, int? page, int? pageSize, IValidator<CatalogAdminSearch> validator, ISender sender, CancellationToken ct) =>
        {
            var search = new CatalogAdminSearch(q, brandId, categoryId, status, page ?? 1, pageSize ?? 24);
            var result = await validator.ValidateAsync(search, ct);
            if (!result.IsValid) return (IResult)Results.ValidationProblem(result.Errors.GroupBy(x => x.PropertyName).ToDictionary(x => x.Key, x => x.Select(e => e.ErrorMessage).ToArray()));
            return Results.Ok(await sender.Send(new AdminProductsQuery(search), ct));
        });
        admin.MapGet("/products/{id:guid}", (Guid id, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
            sender.Send(new AdminProductQuery(id, CanChangeCost(user)), ct));
        admin.MapPost("/products", async (ProductInput input, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
        {
            var id = await sender.Send(new SaveProductCommand(null, input, Actor(user), CanChangeCost(user)), ct);
            return Results.Created($"/api/v1/admin/catalog/products/{id:D}", new CatalogSaved(id));
        });
        admin.MapPut("/products/{id:guid}", async (Guid id, ProductInput input, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
            Results.Ok(new CatalogSaved(await sender.Send(new SaveProductCommand(id, input, Actor(user), CanChangeCost(user)), ct))));
        admin.MapDelete("/products/{id:guid}", async (Guid id, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new ArchiveProductCommand(id, Actor(user)), ct);
            return Results.NoContent();
        });
        admin.MapPost("/products/import", (ProductImportRequest input, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
            sender.Send(new ImportProductsCommand(input, Actor(user), CanChangeCost(user)), ct));
        admin.MapPost("/products/bulk-prices", (BulkPriceRequest input, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
            sender.Send(new BulkPriceCommand(input, Actor(user)), ct));

        api.MapGet("/products/{slug}", (string slug, ISender sender, CancellationToken ct) => sender.Send(new PublicProductQuery(slug), ct))
            .WithTags("Public catalog").AllowAnonymous().AddEndpointFilter(new CatalogErrors());
        return api;
    }
}
