using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using MediatR;

namespace Elvorysa.Api.Payments;
public static class RazorpayWebhookEndpoints
{
    private const int MaxBody = 262144;

    public static RouteGroupBuilder MapRazorpayWebhooks(this RouteGroupBuilder api)
    {
        api.MapPost("/webhooks/razorpay/{mode}", ReceiveAsync).AllowAnonymous().WithTags("Razorpay webhooks");
        api.MapGet("/admin/payment-gateways/razorpay/webhook-events", async (PaymentGatewayMode? mode, string? status, int? page, int? pageSize, ISender sender, CancellationToken ct) =>
        {
            try { return (IResult)Results.Ok(await sender.Send(new RazorpayWebhookEventsQuery(new(mode, status, page ?? 1, pageSize ?? 50)), ct)); }
            catch (GatewayConfigurationException ex) { return Results.Problem(detail: ex.Message, statusCode: ex.Status); }
        }).RequireAuthorization(AuthPolicies.AdminOnly).WithTags("Payment gateway configuration");
        return api;
    }

    private static async Task<IResult> ReceiveAsync(string mode, HttpContext context, IRazorpayWebhookInbox inbox, IWebHostEnvironment environment, CancellationToken ct)
    {
        var request = context.Request;
        if (!environment.IsDevelopment() && !request.IsHttps) return Results.StatusCode(400);
        if (!Enum.TryParse<PaymentGatewayMode>(mode, true, out var parsed) || !Enum.IsDefined(parsed) || !string.Equals(mode, parsed.ToString(), StringComparison.OrdinalIgnoreCase))
            return Results.NotFound();
        if (!request.Headers.TryGetValue("X-Razorpay-Signature", out var signatures) || signatures.Count != 1 || signatures[0] is not { Length: 64 } signature)
            return Results.Unauthorized();
        if (!request.Headers.TryGetValue("x-razorpay-event-id", out var events) || events.Count != 1 || string.IsNullOrWhiteSpace(events[0]) || events[0]!.Length > 200)
            return Results.BadRequest();
        if (request.ContentLength > MaxBody) return Results.StatusCode(413);
        if (request.Headers.ContainsKey("Content-Encoding")) return Results.StatusCode(415);
        using var body = new MemoryStream();
        var buffer = new byte[8192];
        int read;
        while ((read = await request.Body.ReadAsync(buffer.AsMemory(), ct)) != 0)
        {
            if (body.Length + read > MaxBody) return Results.StatusCode(413);
            await body.WriteAsync(buffer.AsMemory(0, read), ct);
        }
        try { return Results.Ok(await inbox.ReceiveAsync(parsed, events[0]!, signature, body.ToArray(), ct)); }
        catch (GatewayConfigurationException ex) { return Results.Problem(detail: ex.Message, statusCode: ex.Status); }
    }
}
