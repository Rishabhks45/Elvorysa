using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using Elvorysa.ApiClient;
using Elvorysa.Contracts;
using Elvorysa.WebServer.Security;
using Elvorysa.WebServer.Services.Catalog;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Elvorysa.WebServer.Controllers;
[AttributeUsage(AttributeTargets.Class)]
internal sealed class UiApiGuardAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        context.HttpContext.Response.Headers.CacheControl = "no-store";
        context.HttpContext.Response.Headers["X-Content-Type-Options"] = "nosniff";
        var executed = await next();
        if (executed.Exception is HttpRequestException)
        {
            executed.ExceptionHandled = true;
            executed.Result = new ObjectResult(new ProblemDetails { Detail = "Backend API unavailable.", Status = StatusCodes.Status502BadGateway })
            {
                StatusCode = StatusCodes.Status502BadGateway
            };
        }
    }
}

[ApiController]
[Route("ui-api")]
[UiApiGuard]
public sealed class UiApiController(IHttpClientFactory factory, WebSessions sessions, IWebHostEnvironment environment, PublicMasterCache publicMasters) : ControllerBase
{
    private const string SessionCookie = "elvorysa_session";
    private const int MaxRequestBytes = 4 * 1024 * 1024;
    private static readonly Regex AdminPath = new(@"^admin/(?:auth/me|email-notifications/logs(?:/[0-9a-fA-F-]{36}/retry)?|gst-invoices/(?:issue|[0-9a-fA-F-]{36}(?:/test-receipt|/pdf|/credits(?:/[0-9a-fA-F-]{36}(?:/pdf)?)?)?)|rewards/(?:capabilities|wallet/adjust|loyalty(?:/adjust)?|gift-cards(?:/issue|/[0-9a-fA-F-]{36}/history)?)|store-settings/(?:business|seo|templates(?:/[0-9a-fA-F-]{36})?)|finance/(?:overview|sales|products|customers|invoices(?:/preview/[0-9a-fA-F-]{36})?)|marketing/(?:(?:coupons|bundles)(?:/[0-9a-fA-F-]{36})?|variants|reviews(?:/[0-9a-fA-F-]{36}/status)?|abandoned-carts)|cms/(?:product-gallery|(?:media|banners|collections|sections)(?:/[0-9a-fA-F-]{36})?|options/(?:products|categories|brands|collections|hero))|(?:customers|backoffice-users)(?:/[0-9a-fA-F-]{36}/status)?|activity-logs|catalog/(?:categories|brands|attributes|attribute-values|category-attributes|tax-rates|products)(?:/[0-9a-fA-F-]{36}(?:/effective-attributes|/generate-variants)?|/import|/bulk-prices)?|inventory(?:/[0-9a-fA-F-]{36}(?:/adjustments|/threshold)?|/low-stock|/summary|/transactions|/reports/valuation)?|payment-gateways/razorpay(?:/Test|/Live|/webhook-events(?:/[0-9a-fA-F-]{36}/retry)?)?|payments/razorpay(?:/[0-9a-fA-F-]{36}/(?:reconcile|recover-order|review-order))?|fulfillment/(?:orders|returns|notifications)(?:/[0-9a-fA-F-]{36}(?:/status)?)?|store-configuration/(?:tax-rates|shipping-methods)(?:/[0-9a-fA-F-]{36})?|refunds/razorpay(?:/returns/[0-9a-fA-F-]{36}|/[0-9a-fA-F-]{36}/recover)?)$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(100));
    private static readonly Regex CustomerPath = new(@"^(?:customer/email-verification/(?:send|confirm)|customer/cart-reminders|customer/gst-invoices/[0-9a-fA-F-]{36}(?:/test-receipt|/pdf|/credits(?:/[0-9a-fA-F-]{36}/pdf)?)?|customer/rewards(?:/history)?|reviews/[0-9a-fA-F-]{36}|customer/account(?:/avatar|/addresses(?:/[0-9a-fA-F-]{36}(?:/default)?)?)?|customer/returns(?:/orders/[0-9a-fA-F-]{36})?|shopping/(?:cart(?:/merge|/items/[0-9a-fA-F-]{36})?|wishlist(?:/[0-9a-fA-F-]{36})?)|checkout/(?:availability|quote|orders(?:/[0-9a-fA-F-]{36}(?:/cancel|/withdraw-cancellation)?)?)|orders/[0-9a-fA-F-]{36}/payments/razorpay(?:/create-order|/verify)?)$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(100));
    private static readonly Regex PublicPath = new(@"^(?:offers|store-settings|reviews/[0-9a-fA-F-]{36}|cms/(?:homepage|collections(?:/[a-z0-9-]{1,180})?)|categories|brands|catalog-filters|products(?:/[a-z0-9-]{1,220})?)$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    private bool SafeUiRequest() => Request.Headers["X-Elvorysa-UI"] == "1" && (!Request.Headers.TryGetValue("Sec-Fetch-Site", out var site) || site == "same-origin");
    private CookieOptions SessionCookieOptions(DateTimeOffset? expires = null) => new()
    {
        HttpOnly = true,
        Secure = Request.IsHttps || !environment.IsDevelopment(),
        SameSite = SameSiteMode.Strict,
        Path = "/",
        Expires = expires,
        IsEssential = true
    };
    private void ClearSession(string? id)
    {
        sessions.Remove(id);
        Response.Cookies.Delete(SessionCookie, SessionCookieOptions());
    }

    private string? CurrentSessionId() => Request.Cookies[SessionCookie];
    private HttpClient BackendClient()
    {
        var client = factory.CreateClient("BackendBff");
        if (Request.IsHttps)
            client.DefaultRequestHeaders.TryAddWithoutValidation("X-Elvorysa-Forwarded-Proto", "https");
        return client;
    }

    private async Task<IActionResult> CopyResponseAsync(HttpResponseMessage response, CancellationToken ct)
    {
        Response.StatusCode = (int)response.StatusCode;
        if (response.Content.Headers.ContentType is { } type && type.MediaType is "application/json" or "application/problem+json")
        {
            Response.ContentType = type.ToString();
            await response.Content.CopyToAsync(Response.Body, ct);
        }

        return new EmptyResult();
    }

    private static async Task<AuthResponse> ReadAuthAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            return await response.ReadDataAsync<AuthResponse>(ct);
        }
        catch (Exception ex)when (ex is InvalidOperationException or System.Text.Json.JsonException)
        {
            throw new HttpRequestException("Invalid authentication response.");
        }
    }

    private static async Task<bool> RefreshIfNeededAsync(WebSessions.Entry entry, HttpClient http, CancellationToken ct)
    {
        if (entry.Revoked || entry.Auth.RefreshTokenExpiresAt <= DateTimeOffset.UtcNow)
            return false;
        if (entry.Auth.AccessTokenExpiresAt > DateTimeOffset.UtcNow.AddSeconds(45))
            return true;
        using var response = await http.PostAsJsonAsync("api/v1/auth/refresh-token", new RefreshTokenRequest(entry.Auth.RefreshToken), ct);
        if (!response.IsSuccessStatusCode)
        {
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest)
                return false;
            throw new HttpRequestException("Refresh unavailable.");
        }

        entry.Auth = await ReadAuthAsync(response, ct);
        return true;
    }

    private async Task<IActionResult> SignInAsync(string action, object input, CancellationToken ct)
    {
        if (!SafeUiRequest())
            return StatusCode(StatusCodes.Status403Forbidden);
        using var http = BackendClient();
        using var response = await http.PostAsJsonAsync("api/v1/auth/" + action, input, ct);
        if (!response.IsSuccessStatusCode)
            return await CopyResponseAsync(response, ct);
        var auth = await ReadAuthAsync(response, ct);
        var oldId = CurrentSessionId();
        var old = sessions.Find(oldId);
        if (old is not null)
        {
            await old.Gate.WaitAsync(ct);
            try
            {
                old.Revoked = true;
            }
            finally
            {
                old.Gate.Release();
            }

            sessions.Remove(oldId);
        }

        var id = sessions.Add(auth);
        Response.Cookies.Append(SessionCookie, id, SessionCookieOptions(auth.RefreshTokenExpiresAt));
        return Ok(ApiResponse<UserProfileDto>.Ok(auth.User));
    }

    private async Task<IActionResult> ForwardAuthJsonPostAsync(string endpoint, object input, CancellationToken ct)
    {
        if (!SafeUiRequest())
            return StatusCode(StatusCodes.Status403Forbidden);
        using var http = BackendClient();
        using var response = await http.PostAsJsonAsync("api/v1/auth/" + endpoint, input, ct);
        return await CopyResponseAsync(response, ct);
    }

    private async Task<IActionResult> ForwardAsync(string path, CancellationToken ct)
    {
        var avatarRead = path == "customer/account/avatar" && HttpMethods.IsGet(Request.Method) && Request.Path == "/account-avatar";
        if (!SafeUiRequest() && !(avatarRead && (!Request.Headers.TryGetValue("Sec-Fetch-Site", out var site) || site == "same-origin" || site == "none")))
            return StatusCode(StatusCodes.Status403Forbidden);
        var isPublic = PublicPath.IsMatch(path) && HttpMethods.IsGet(Request.Method);
        var isAdmin = AdminPath.IsMatch(path);
        var isCustomer = !isPublic && CustomerPath.IsMatch(path);
        var isMe = path == "auth/me" && HttpMethods.IsGet(Request.Method);
        var isLogout = path == "auth/logout" && HttpMethods.IsPost(Request.Method);
        if (!isPublic && !isAdmin && !isCustomer && !isMe && !isLogout)
            return NotFound();
        using var http = BackendClient();
        var id = CurrentSessionId();
        var entry = isPublic ? null : sessions.Find(id);
        if (!isPublic && entry is null)
        {
            ClearSession(id);
            return Unauthorized();
        }

        if (entry is not null)
            await entry.Gate.WaitAsync(ct);
        try
        {
            if (entry is not null && !await RefreshIfNeededAsync(entry, http, ct))
            {
                entry.Revoked = true;
                ClearSession(id);
                return Unauthorized();
            }

            if (isAdmin && entry!.Auth.User.Role is not (UserRole.Admin or UserRole.BackofficeUser))
                return StatusCode(StatusCodes.Status403Forbidden);
            if (isAdmin && (path.StartsWith("admin/email-notifications/", StringComparison.OrdinalIgnoreCase) || path.StartsWith("admin/gst-invoices/", StringComparison.OrdinalIgnoreCase) || path.StartsWith("admin/rewards/", StringComparison.OrdinalIgnoreCase) || path.StartsWith("admin/store-settings/", StringComparison.OrdinalIgnoreCase) || path.StartsWith("admin/finance/", StringComparison.OrdinalIgnoreCase) || path.StartsWith("admin/marketing/", StringComparison.OrdinalIgnoreCase) || path.StartsWith("admin/cms/", StringComparison.OrdinalIgnoreCase) || path.StartsWith("admin/customers", StringComparison.OrdinalIgnoreCase) || path.StartsWith("admin/backoffice-users", StringComparison.OrdinalIgnoreCase) || path.Equals("admin/activity-logs", StringComparison.OrdinalIgnoreCase)) && entry!.Auth.User.Role != UserRole.Admin)
                return StatusCode(StatusCodes.Status403Forbidden);
            if (isCustomer && entry!.Auth.User.Role != UserRole.Customer)
                return StatusCode(StatusCodes.Status403Forbidden);
            using var request = new HttpRequestMessage(new HttpMethod(Request.Method), "api/v1/" + path + Request.QueryString.Value);
            if (entry is not null)
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", entry.Auth.AccessToken);
            if (HttpMethods.IsPost(Request.Method) || HttpMethods.IsPut(Request.Method))
            {
                if (!isLogout && !path.EndsWith("/create-order", StringComparison.OrdinalIgnoreCase))
                {
                    if (Request.ContentLength > MaxRequestBytes)
                        return StatusCode(StatusCodes.Status413PayloadTooLarge);
                    if (!Request.HasJsonContentType())
                        return StatusCode(StatusCodes.Status415UnsupportedMediaType);
                    using var buffer = new MemoryStream();
                    var chunk = new byte[8192];
                    int read;
                    while ((read = await Request.Body.ReadAsync(chunk.AsMemory(), ct)) != 0)
                    {
                        if (buffer.Length + read > MaxRequestBytes)
                            return StatusCode(StatusCodes.Status413PayloadTooLarge);
                        await buffer.WriteAsync(chunk.AsMemory(0, read), ct);
                    }

                    request.Content = new ByteArrayContent(buffer.ToArray());
                    request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
                }
            }

            var timing = System.Diagnostics.Stopwatch.StartNew();
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            Response.Headers["Server-Timing"] = "backend;dur=" + timing.Elapsed.TotalMilliseconds.ToString("F1", CultureInfo.InvariantCulture);
            if(response.IsSuccessStatusCode&&!HttpMethods.IsGet(Request.Method)&&
               (path.StartsWith("admin/catalog/",StringComparison.OrdinalIgnoreCase)||
                path.StartsWith("admin/store-settings/",StringComparison.OrdinalIgnoreCase)))
                publicMasters.Invalidate();
            if (entry is not null && (response.StatusCode == HttpStatusCode.Unauthorized || isLogout))
            {
                entry.Revoked = true;
                ClearSession(id);
            }

            if (avatarRead && response.IsSuccessStatusCode && response.Content.Headers.ContentType?.MediaType == "image/png")
                return File(await response.Content.ReadAsByteArrayAsync(ct), "image/png");
            return await CopyResponseAsync(response, ct);
        }
        finally
        {
            entry?.Gate.Release();
        }
    }

    [HttpPost("login")]
    public Task<IActionResult> Login([FromBody] LoginRequest input, CancellationToken ct) => SignInAsync("login", input, ct);
    [HttpPost("register")]
    public Task<IActionResult> Register([FromBody] RegisterRequest input, CancellationToken ct) => SignInAsync("register", input, ct);
    [HttpPost("forgot-password")]
    public Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest input, CancellationToken ct) => ForwardAuthJsonPostAsync("forgot-password", input, ct);
    [HttpPost("reset-password")]
    public Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest input, CancellationToken ct) => ForwardAuthJsonPostAsync("reset-password", input, ct);
    [HttpGet("/account-avatar")]
    public Task<IActionResult> Avatar(CancellationToken ct) => ForwardAsync("customer/account/avatar", ct);
    [AcceptVerbs("GET", "POST", "PUT", "DELETE", Route = "backend/{**path}")]
    public Task<IActionResult> Backend(string path, CancellationToken ct) => ForwardAsync(path ?? "", ct);
}
