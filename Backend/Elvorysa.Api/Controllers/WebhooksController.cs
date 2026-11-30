using Elvorysa.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Elvorysa.Application.Payments;
namespace Elvorysa.Api.Controllers;

[Route("api/v1/webhooks/razorpay")]
[AllowAnonymous]
public sealed class WebhooksController(ISender sender, IWebHostEnvironment environment, IConfiguration configuration) : ControllerBase
{
    private const int MaxBody = 262144;

    [HttpPost("{mode}")]
    [RequestSizeLimit(MaxBody)]
    [ProducesResponseType<WebhookReceipt>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Receive(string mode, CancellationToken ct)
    {
        var request = Request;
        if (!environment.IsDevelopment() && !request.IsHttps && !Elvorysa.Api.Auth.TrustedBffProxy.IsAuthorized(request, configuration)) return StatusCode(400);
        if (!Enum.TryParse<PaymentGatewayMode>(mode, true, out var parsed) || !Enum.IsDefined(parsed) || !string.Equals(mode, parsed.ToString(), StringComparison.OrdinalIgnoreCase))
            return NotFound();
        if (!request.Headers.TryGetValue("X-Razorpay-Signature", out var signatures) || signatures.Count != 1 || signatures[0] is not { Length: 64 } signature)
            return Unauthorized();
        if (!request.Headers.TryGetValue("x-razorpay-event-id", out var events) || events.Count != 1 || string.IsNullOrWhiteSpace(events[0]) || events[0]!.Length > 200)
            return BadRequest();
        if (request.ContentLength > MaxBody) return StatusCode(413);
        if (request.Headers.ContainsKey("Content-Encoding")) return StatusCode(415);
        using var body = new MemoryStream();
        var buffer = new byte[8192];
        int read;
        while ((read = await request.Body.ReadAsync(buffer.AsMemory(), ct)) != 0)
        {
            if (body.Length + read > MaxBody) return StatusCode(413);
            await body.WriteAsync(buffer.AsMemory(0, read), ct);
        }
        var command = new ReceiveRazorpayWebhookCommand(parsed, events[0]!, signature, body.ToArray());
        return Ok(await sender.Send(command, ct));
    }
}
