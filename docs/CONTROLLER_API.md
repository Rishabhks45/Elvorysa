# Controller-based API

All existing business API routes retain the /api/v1 prefix, HTTP methods, role policies, rate limits, validation, status codes and CQRS handlers. Controllers live in Backend/Elvorysa.Api/Controllers; Program.cs uses AddControllers and MapControllers. The old minimal business endpoint registration files are removed. Development OpenAPI still uses MapOpenApi; the separate web host's same-origin session bridge remains minimal endpoints by design.

Use ApiControllerBase and explicit typed ActionResult<ApiResponse<T>> actions, primary constructor DI (ISender), [FromBody], [FromQuery], [Authorize] or [AllowAnonymous], [EnableRateLimiting], [ProducesResponseType], and CancellationToken. ApiExceptionHandler maps expected application exceptions and FluentValidation errors, sanitizes unexpected errors, and MVC model binding errors use the same envelope. Status code pages provide a JSON envelope for otherwise empty error responses.

Success example: {"success":true,"message":"Login successful.","data":{...},"errors":null}
Error example: {"success":false,"message":"Validation failed.","data":null,"errors":{"Email":["..."]}}

HTTP 204 remains bodyless. Webhook POST success remains the raw WebhookReceipt acknowledgement after durable ingestion; signature verification still uses exact raw bytes. Webhook errors retain non-2xx status. No change to database entities or migrations. No payment reconciliation activation.

This response-shape change is breaking for clients that deserialize the old bare DTO. Shared ApiClient, web BFF authentication exchange and browser UiApi have been updated together. Update third-party clients accordingly. Existing auth and catalog/inventory/webhook tests remain; ControllerResponseTests covers envelope shape. Source review only; run dotnet build Elvorysa.Core.slnx and dotnet test Elvorysa.Core.slnx locally. No database update is required for this controller refactor.
