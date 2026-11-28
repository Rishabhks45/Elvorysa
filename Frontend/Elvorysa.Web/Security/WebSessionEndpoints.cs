using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Elvorysa.Contracts;
using Elvorysa.ApiClient;
using Microsoft.Extensions.Caching.Memory;

namespace Elvorysa.Web.Security;

// Opaque cookie identifies a server-side session; JWTs never enter browser storage.
public sealed class WebSessions : IDisposable
{
    private readonly MemoryCache cache = new(new MemoryCacheOptions { SizeLimit = 10000 });
    public sealed class Entry(AuthResponse auth)
    {
        public AuthResponse Auth { get; set; } = auth;
        public SemaphoreSlim Gate { get; } = new(1, 1);
        public bool Revoked { get; set; }
    }
    public string Add(AuthResponse auth)
    {
        var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        cache.Set(id, new Entry(auth), new MemoryCacheEntryOptions { Size = 1, AbsoluteExpiration = auth.RefreshTokenExpiresAt });
        return id;
    }
    public Entry? Find(string? id) => id is { Length: 64 } && cache.TryGetValue<Entry>(id, out var entry) ? entry : null;
    public void Remove(string? id) { if (id is not null) cache.Remove(id); }
    public void Dispose() => cache.Dispose();
}
public static class WebSessionEndpoints
{
    private const string Cookie = "elvorysa_session";
    private const int MaxRequest = 4 * 1024 * 1024;
    private static readonly Regex AdminPath = new(@"^admin/(?:catalog/(?:categories|brands|attributes|attribute-values|category-attributes|tax-rates|products)(?:/[0-9a-fA-F-]{36}(?:/effective-attributes|/generate-variants)?|/import|/bulk-prices)?|inventory(?:/[0-9a-fA-F-]{36}(?:/adjustments|/threshold)?|/low-stock|/summary|/transactions|/reports/valuation)?|payment-gateways/razorpay(?:/Test|/Live|/webhook-events)?|payments/razorpay(?:/[0-9a-fA-F-]{36}/(?:reconcile|recover-order))?|fulfillment/(?:orders|returns)(?:/[0-9a-fA-F-]{36}/status)?|store-configuration/(?:tax-rates|shipping-methods)(?:/[0-9a-fA-F-]{36})?|refunds/razorpay(?:/returns/[0-9a-fA-F-]{36}|/[0-9a-fA-F-]{36}/recover)?)$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(100));
    private static readonly Regex CustomerPath = new(@"^(?:customer/account(?:/avatar|/addresses(?:/[0-9a-fA-F-]{36}(?:/default)?)?)?|customer/returns(?:/orders/[0-9a-fA-F-]{36})?|shopping/(?:cart(?:/items/[0-9a-fA-F-]{36})?|wishlist(?:/[0-9a-fA-F-]{36})?)|checkout/(?:availability|quote|orders(?:/[0-9a-fA-F-]{36})?)|orders/[0-9a-fA-F-]{36}/payments/razorpay(?:/create-order|/verify)?)$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(100));
    private static readonly Regex PublicPath = new(@"^(?:categories|brands|catalog-filters|products(?:/[a-z0-9-]{1,220})?)$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
    private static bool Safe(HttpContext c) => c.Request.Headers["X-Elvorysa-UI"] == "1" &&
        (!c.Request.Headers.TryGetValue("Sec-Fetch-Site", out var site) || site == "same-origin");
    private static CookieOptions Options(HttpContext c, DateTimeOffset? expires = null) => new()
    { HttpOnly = true, Secure = c.Request.IsHttps || !c.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment(), SameSite = SameSiteMode.Strict, Path = "/", Expires = expires, IsEssential = true };
    private static void Clear(HttpContext c, WebSessions sessions, string? id) { sessions.Remove(id); c.Response.Cookies.Delete(Cookie, Options(c)); }
    private static string? Id(HttpContext c) => c.Request.Cookies[Cookie];
    private static HttpClient Backend(IHttpClientFactory factory) => factory.CreateClient("BackendBff");
    private static async Task<IResult> CopyResponse(HttpResponseMessage response, HttpContext context, CancellationToken ct)
    {
        context.Response.StatusCode = (int)response.StatusCode;
        if (response.Content.Headers.ContentType is { } type && type.MediaType is "application/json" or "application/problem+json")
        {
            context.Response.ContentType = type.ToString();
            await response.Content.CopyToAsync(context.Response.Body, ct);
        }
        return Results.Empty;
    }
    private static async Task<AuthResponse> ReadAuth(HttpResponseMessage response, CancellationToken ct)
    {
        try { return await response.ReadDataAsync<AuthResponse>(ct); }
        catch (Exception ex) when (ex is InvalidOperationException or System.Text.Json.JsonException) { throw new HttpRequestException("Invalid authentication response."); }
    }
    private static async Task<bool> RefreshIfNeeded(WebSessions.Entry entry, HttpClient http, CancellationToken ct)
    {
        if (entry.Revoked || entry.Auth.RefreshTokenExpiresAt <= DateTimeOffset.UtcNow) return false;
        if (entry.Auth.AccessTokenExpiresAt > DateTimeOffset.UtcNow.AddSeconds(45)) return true;
        using var response = await http.PostAsJsonAsync("api/v1/auth/refresh-token", new RefreshTokenRequest(entry.Auth.RefreshToken), ct);
        if (!response.IsSuccessStatusCode) { if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest) return false; throw new HttpRequestException("Refresh unavailable."); }
        entry.Auth = await ReadAuth(response, ct);
        return true;
    }
    private static async Task<IResult> SignIn(HttpContext c, IHttpClientFactory factory, WebSessions sessions, string action, object input, CancellationToken ct)
    {
        if (!Safe(c)) return Results.StatusCode(403);
        using var http = Backend(factory);
        using var response = await http.PostAsJsonAsync("api/v1/auth/" + action, input, ct);
        if (!response.IsSuccessStatusCode) return await CopyResponse(response, c, ct);
        var auth = await ReadAuth(response, ct);
        var oldId = Id(c); var old = sessions.Find(oldId);
        if (old is not null)
        {
            await old.Gate.WaitAsync(ct);
            try { old.Revoked = true; } finally { old.Gate.Release(); }
            sessions.Remove(oldId);
        }
        var id = sessions.Add(auth);
        c.Response.Cookies.Append(Cookie, id, Options(c, auth.RefreshTokenExpiresAt));
        return Results.Ok(ApiResponse<UserProfileDto>.Ok(auth.User));
    }
    private static async Task<IResult> Forward(HttpContext c, IHttpClientFactory factory, WebSessions sessions, string path, CancellationToken ct)
    {
        var avatarRead=path=="customer/account/avatar"&&HttpMethods.IsGet(c.Request.Method)&&c.Request.Path=="/account-avatar";
        if (!Safe(c)&&!(avatarRead&&(!c.Request.Headers.TryGetValue("Sec-Fetch-Site",out var site)||site=="same-origin"||site=="none"))) return Results.StatusCode(403);
        var isPublic = PublicPath.IsMatch(path) && HttpMethods.IsGet(c.Request.Method);
        var isAdmin = AdminPath.IsMatch(path);
        var isCustomer = CustomerPath.IsMatch(path);
        var isMe = path == "auth/me" && HttpMethods.IsGet(c.Request.Method);
        var isLogout = path == "auth/logout" && HttpMethods.IsPost(c.Request.Method);
        if (!isPublic && !isAdmin && !isCustomer && !isMe && !isLogout) return Results.NotFound();
        using var http = Backend(factory);
        var id = Id(c); var entry = isPublic ? null : sessions.Find(id);
        if (!isPublic && entry is null) { Clear(c, sessions, id); return Results.Unauthorized(); }
        if (entry is not null) await entry.Gate.WaitAsync(ct);
        try
        {
            if (entry is not null && !await RefreshIfNeeded(entry, http, ct)) { entry.Revoked = true; Clear(c, sessions, id); return Results.Unauthorized(); }
            if (isAdmin && entry!.Auth.User.Role is not (UserRole.Admin or UserRole.BackofficeUser)) return Results.StatusCode(403);
            if (isCustomer && entry!.Auth.User.Role != UserRole.Customer) return Results.StatusCode(403);
            using var request = new HttpRequestMessage(new HttpMethod(c.Request.Method), "api/v1/" + path + c.Request.QueryString.Value);
            if (entry is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", entry.Auth.AccessToken);
            if (HttpMethods.IsPost(c.Request.Method) || HttpMethods.IsPut(c.Request.Method))
            {
                if (!isLogout && !path.EndsWith("/create-order",StringComparison.OrdinalIgnoreCase))
                {
                    if (c.Request.ContentLength > MaxRequest) return Results.StatusCode(413);
                    if (!c.Request.HasJsonContentType()) return Results.StatusCode(415);
                    using var buffer = new MemoryStream();
                    var chunk = new byte[8192]; int n;
                    while ((n = await c.Request.Body.ReadAsync(chunk.AsMemory(), ct)) != 0)
                    {
                        if (buffer.Length + n > MaxRequest) return Results.StatusCode(413);
                        await buffer.WriteAsync(chunk.AsMemory(0,n),ct);
                    }
                    request.Content = new ByteArrayContent(buffer.ToArray());
                    request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
                }
            }
            var timing=System.Diagnostics.Stopwatch.StartNew();
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            c.Response.Headers["Server-Timing"]="backend;dur="+timing.Elapsed.TotalMilliseconds.ToString("F1",System.Globalization.CultureInfo.InvariantCulture);
            if (entry is not null && (response.StatusCode == HttpStatusCode.Unauthorized || isLogout))
            {
                entry.Revoked = true; Clear(c, sessions, id);
            }
            if(avatarRead&&response.IsSuccessStatusCode&&response.Content.Headers.ContentType?.MediaType=="image/png")
            {
                c.Response.Headers.CacheControl="private,no-store";c.Response.Headers["X-Content-Type-Options"]="nosniff";return Results.File(await response.Content.ReadAsByteArrayAsync(ct),"image/png");
            }
            return await CopyResponse(response,c,ct);
        }
        finally { entry?.Gate.Release(); }
    }
    public static void MapWebSessions(this WebApplication app)
    {
        app.MapGet("/account-avatar", (HttpContext c,IHttpClientFactory f,WebSessions s,CancellationToken ct)=>Forward(c,f,s,"customer/account/avatar",ct));
        var ui = app.MapGroup("/ui-api");
        ui.AddEndpointFilter(async (context, next) =>
        {
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            context.HttpContext.Response.Headers["X-Content-Type-Options"] = "nosniff";
            try { return await next(context); }
            catch (HttpRequestException) { return Results.Problem("Backend API unavailable.",statusCode:502); }
        });
        ui.MapPost("/login", (HttpContext c, IHttpClientFactory f, WebSessions s, LoginRequest input, CancellationToken ct) => SignIn(c,f,s,"login",input,ct));
        ui.MapPost("/register", (HttpContext c, IHttpClientFactory f, WebSessions s, RegisterRequest input, CancellationToken ct) => SignIn(c,f,s,"register",input,ct));
        ui.MapPost("/forgot-password", async (HttpContext c, IHttpClientFactory f, ForgotPasswordRequest input, CancellationToken ct) =>
        {
            if (!Safe(c)) return Results.StatusCode(403);
            using var http = Backend(f); using var response = await http.PostAsJsonAsync("api/v1/auth/forgot-password",input,ct);
            return await CopyResponse(response,c,ct);
        });
        ui.MapPost("/reset-password", async (HttpContext c, IHttpClientFactory f, ResetPasswordRequest input, CancellationToken ct) =>
        {
            if (!Safe(c)) return Results.StatusCode(403);
            using var http = Backend(f); using var response = await http.PostAsJsonAsync("api/v1/auth/reset-password",input,ct);
            return await CopyResponse(response,c,ct);
        });
        ui.MapMethods("/backend/{**path}", new[]{"GET","POST","PUT","DELETE"}, Forward);
    }
}
