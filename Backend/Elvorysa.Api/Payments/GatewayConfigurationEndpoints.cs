using System.Security.Claims;
using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using MediatR;

namespace Elvorysa.Api.Payments;
public static class GatewayConfigurationEndpoints
{
    private sealed class GatewayErrors : IEndpointFilter
    {
        public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
        {
            try { return await next(context); }
            catch (GatewayConfigurationException ex) { return Results.Problem(detail: ex.Message, statusCode: ex.Status); }
        }
    }
    public static RouteGroupBuilder MapGatewayConfiguration(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/admin/payment-gateways/razorpay").WithTags("Payment gateway configuration")
            .RequireAuthorization(AuthPolicies.AdminOnly).AddEndpointFilter(new GatewayErrors());
        group.MapGet("", (ISender sender, CancellationToken ct) => sender.Send(new ListRazorpayConfigurationsQuery(), ct));
        group.MapPut("/{mode}", (PaymentGatewayMode mode, SaveRazorpayConfigurationRequest input, ClaimsPrincipal user, ISender sender, CancellationToken ct) =>
            sender.Send(new SaveRazorpayConfigurationCommand(mode, input, Guid.Parse(user.FindFirst("sub")!.Value)), ct));
        return api;
    }
}
