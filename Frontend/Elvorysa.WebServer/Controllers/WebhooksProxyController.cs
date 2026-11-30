using System.Net.Http.Headers;
using Elvorysa.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Elvorysa.WebServer.Controllers;

/// <summary>
/// Receives HTTPS Razorpay webhooks on the TLS host and forwards the exact raw signed payload to the backend API.
/// </summary>
[ApiController]
[Route("api/v1/webhooks/razorpay")]
[AllowAnonymous]
public sealed class WebhooksProxyController(IHttpClientFactory httpClientFactory, IWebHostEnvironment environment) : ControllerBase
{
    private const int MaxBodyBytes = 262144;

    [HttpPost("{mode}")]
    [RequestSizeLimit(MaxBodyBytes)]
    public async Task<IActionResult> Forward(string mode, CancellationToken ct)
    {
        if (!environment.IsDevelopment() && !Request.IsHttps)
            return StatusCode(StatusCodes.Status400BadRequest);

        if (!Enum.TryParse<PaymentGatewayMode>(mode, true, out var parsed) || !Enum.IsDefined(parsed) || !string.Equals(mode, parsed.ToString(), StringComparison.OrdinalIgnoreCase))
            return NotFound();

        if (!Request.Headers.TryGetValue("X-Razorpay-Signature", out var signatures) || signatures.Count != 1 || signatures[0] is not { Length: 64 } signature)
            return Unauthorized();

        if (!Request.Headers.TryGetValue("x-razorpay-event-id", out var events) || events.Count != 1 || string.IsNullOrWhiteSpace(events[0]) || events[0]!.Length > 200)
            return BadRequest();

        if (Request.ContentLength > MaxBodyBytes)
            return StatusCode(StatusCodes.Status413PayloadTooLarge);

        if (Request.Headers.ContainsKey("Content-Encoding"))
            return StatusCode(StatusCodes.Status415UnsupportedMediaType);

        using var buffer = new MemoryStream();
        var chunk = new byte[8192];
        int read;
        while ((read = await Request.Body.ReadAsync(chunk.AsMemory(), ct)) != 0)
        {
            if (buffer.Length + read > MaxBodyBytes)
                return StatusCode(StatusCodes.Status413PayloadTooLarge);
            await buffer.WriteAsync(chunk.AsMemory(0, read), ct);
        }

        using var client = httpClientFactory.CreateClient("BackendBff");
        using var message = new HttpRequestMessage(HttpMethod.Post, "api/v1/webhooks/razorpay/" + parsed.ToString().ToLowerInvariant());
        var content = new ByteArrayContent(buffer.ToArray());
        content.Headers.ContentType = MediaTypeHeaderValue.TryParse(Request.ContentType, out var parsedMediaType)
            ? parsedMediaType
            : new MediaTypeHeaderValue("application/json");
        message.Content = content;
        message.Headers.TryAddWithoutValidation("X-Elvorysa-Forwarded-Proto", "https");
        message.Headers.TryAddWithoutValidation("X-Razorpay-Signature", signature);
        message.Headers.TryAddWithoutValidation("x-razorpay-event-id", events[0]!);

        using var response = await client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, ct);
        var responseBytes = await response.Content.ReadAsByteArrayAsync(ct);
        Response.StatusCode = (int)response.StatusCode;
        if (responseBytes.Length > 0)
        {
            Response.ContentType = response.Content.Headers.ContentType?.ToString() ?? "application/json";
            await Response.Body.WriteAsync(responseBytes, ct);
        }
        return new EmptyResult();
    }
}
