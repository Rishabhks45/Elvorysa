using System.Security.Claims;
using Elvorysa.Application.Inventory;
using Elvorysa.Contracts;
using FluentValidation;
using MediatR;

namespace Elvorysa.Api.Inventory;

public static class InventoryEndpoints
{
    private static Guid Actor(ClaimsPrincipal user) => Guid.Parse(user.FindFirst("sub")!.Value);

    private sealed class InventoryErrors : IEndpointFilter
    {
        public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
        {
            try { return await next(context); }
            catch (InventoryException ex) { return Results.Problem(detail: ex.Message, statusCode: ex.Status); }
        }
    }

    private static async Task<IResult?> Validate<T>(T request, IValidator<T> validator, CancellationToken ct)
    {
        var result = await validator.ValidateAsync(request, ct);
        return result.IsValid ? null : Results.ValidationProblem(result.Errors.GroupBy(x => x.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(x => x.ErrorMessage).ToArray()));
    }

    public static RouteGroupBuilder MapInventoryManagement(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/admin/inventory").WithTags("Inventory management")
            .RequireAuthorization(AuthPolicies.StaffOnly).AddEndpointFilter(new InventoryErrors());
        group.MapGet("", async (string? q, Guid? brandId, Guid? productId, bool? lowStockOnly, bool? isActive, int? page, int? pageSize, IValidator<InventorySearch> validator, ISender sender, CancellationToken ct) =>
        {
            var search = new InventorySearch(q, brandId, productId, lowStockOnly ?? false, isActive, page ?? 1, pageSize ?? 24);
            if (await Validate(search, validator, ct) is { } error) return error;
            return Results.Ok(await sender.Send(new ListInventoryQuery(search), ct));
        });
        group.MapGet("/low-stock", async (string? q, Guid? brandId, Guid? productId, int? page, int? pageSize, IValidator<InventorySearch> validator, ISender sender, CancellationToken ct) =>
        {
            var search = new InventorySearch(q, brandId, productId, true, true, page ?? 1, pageSize ?? 24);
            if (await Validate(search, validator, ct) is { } error) return error;
            return Results.Ok(await sender.Send(new ListInventoryQuery(search), ct));
        });
        group.MapGet("/summary", (ISender sender, CancellationToken ct) => sender.Send(new InventorySummaryQuery(), ct));
        group.MapGet("/reports/valuation", (ISender sender, CancellationToken ct) => sender.Send(new InventoryReportQuery(), ct))
            .RequireAuthorization(AuthPolicies.AdminOnly);
        group.MapGet("/transactions", async (Guid? variantId, StockMovementType? type, DateTimeOffset? from, DateTimeOffset? to, int? page, int? pageSize, IValidator<StockHistorySearch> validator, ISender sender, CancellationToken ct) =>
        {
            var search = new StockHistorySearch(variantId, type, from, to, page ?? 1, pageSize ?? 50);
            if (await Validate(search, validator, ct) is { } error) return error;
            return Results.Ok(await sender.Send(new StockHistoryQuery(search), ct));
        });
        group.MapGet("/{variantId:guid}", (Guid variantId, ISender sender, CancellationToken ct) => sender.Send(new GetInventoryQuery(variantId), ct));
        group.MapPost("/{variantId:guid}/adjustments", async (Guid variantId, StockAdjustmentRequest input, ClaimsPrincipal user, IValidator<StockAdjustmentRequest> validator, ISender sender, CancellationToken ct) =>
        {
            if (await Validate(input, validator, ct) is { } error) return error;
            return Results.Ok(await sender.Send(new AdjustStockCommand(variantId, input, Actor(user)), ct));
        });
        group.MapPut("/{variantId:guid}/threshold", async (Guid variantId, StockThresholdRequest input, ClaimsPrincipal user, IValidator<StockThresholdRequest> validator, ISender sender, CancellationToken ct) =>
        {
            if (await Validate(input, validator, ct) is { } error) return error;
            await sender.Send(new SetStockThresholdCommand(variantId, input, Actor(user)), ct);
            return Results.NoContent();
        });
        return api;
    }
}
