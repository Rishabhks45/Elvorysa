using Elvorysa.Application.Auth;
using Elvorysa.Contracts;
using FluentValidation;
using MediatR;
using System.Security.Claims;

namespace Elvorysa.Api.Auth;

public static class AuthEndpoints
{
    private static string? Ip(HttpContext context) => context.Connection.RemoteIpAddress?.ToString();
    private static Guid UserId(ClaimsPrincipal user) => Guid.Parse(user.FindFirst("sub")!.Value);
    private static Guid SessionId(ClaimsPrincipal user) => Guid.Parse(user.FindFirst("sid")!.Value);

    private static async Task<IResult?> Validate<T>(T request, IValidator<T> validator, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(request, ct);
        return validation.IsValid ? null : Results.ValidationProblem(validation.Errors.GroupBy(x => x.PropertyName)
            .ToDictionary(x => x.Key, x => x.Select(e => e.ErrorMessage).ToArray()));
    }

    private static IResult SessionResult(AuthResult result) => result.Status switch
    {
        AuthStatus.Success when result.Session is not null => Results.Ok(result.Session),
        AuthStatus.Conflict => Results.Conflict(new MessageResponse("Unable to register this email.")),
        _ => Results.Json(new MessageResponse("Invalid credentials or session."), statusCode: 401)
    };

    public static RouteGroupBuilder MapElvorysaAuth(this RouteGroupBuilder api)
    {
        var auth = api.MapGroup("/auth").WithTags("Authentication");
        auth.MapPost("/register", async (RegisterRequest request, IValidator<RegisterRequest> validator, ISender sender, HttpContext context, CancellationToken ct) =>
            await Validate(request, validator, ct) ?? SessionResult(await sender.Send(new RegisterCommand(request, Ip(context)), ct)))
            .AllowAnonymous().RequireRateLimiting(AuthSetup.PublicAuthLimit);
        auth.MapPost("/login", async (LoginRequest request, IValidator<LoginRequest> validator, ISender sender, HttpContext context, CancellationToken ct) =>
            await Validate(request, validator, ct) ?? SessionResult(await sender.Send(new LoginCommand(request, Ip(context)), ct)))
            .AllowAnonymous().RequireRateLimiting(AuthSetup.PublicAuthLimit);
        auth.MapPost("/refresh-token", async (RefreshTokenRequest request, IValidator<RefreshTokenRequest> validator, ISender sender, HttpContext context, CancellationToken ct) =>
            await Validate(request, validator, ct) ?? SessionResult(await sender.Send(new RefreshCommand(request, Ip(context)), ct)))
            .AllowAnonymous().RequireRateLimiting(AuthSetup.PublicAuthLimit);
        auth.MapPost("/forgot-password", async (ForgotPasswordRequest request, IValidator<ForgotPasswordRequest> validator, ISender sender, CancellationToken ct) =>
        {
            if (await Validate(request, validator, ct) is { } error) return error;
            var result = await sender.Send(new ForgotPasswordCommand(request), ct);
            if (result.Status == AuthStatus.Unavailable)
                return Results.Json(new MessageResponse("Password reset delivery is not configured."), statusCode: 503);
            return Results.Accepted(value: new MessageResponse("If the account is eligible, a password reset link will be sent."));
        }).AllowAnonymous().RequireRateLimiting(AuthSetup.ResetLimit);
        auth.MapPost("/reset-password", async (ResetPasswordRequest request, IValidator<ResetPasswordRequest> validator, ISender sender, CancellationToken ct) =>
        {
            if (await Validate(request, validator, ct) is { } error) return error;
            var result = await sender.Send(new ResetPasswordCommand(request), ct);
            return result.Status == AuthStatus.Success
                ? Results.Ok(new MessageResponse("Password updated. Sign in again."))
                : Results.BadRequest(new MessageResponse("Invalid or expired reset link."));
        }).AllowAnonymous().RequireRateLimiting(AuthSetup.ResetLimit);
        auth.MapGet("/me", async (ClaimsPrincipal principal, ISender sender, CancellationToken ct) =>
        {
            var user = await sender.Send(new GetProfileQuery(UserId(principal)), ct);
            return user is null ? Results.Unauthorized() : Results.Ok(user);
        }).RequireAuthorization();
        auth.MapPost("/logout", async (ClaimsPrincipal principal, HttpContext context, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new LogoutCommand(UserId(principal), SessionId(principal), Ip(context)), ct);
            return Results.NoContent();
        }).RequireAuthorization();
        auth.MapPost("/logout-all", async (ClaimsPrincipal principal, HttpContext context, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new LogoutCommand(UserId(principal), SessionId(principal), Ip(context), true), ct);
            return Results.NoContent();
        }).RequireAuthorization();
        var staff = api.MapGroup("/admin/auth").WithTags("Staff authentication").RequireAuthorization(AuthPolicies.StaffOnly);
        staff.MapGet("/me", async (ClaimsPrincipal principal, ISender sender, CancellationToken ct) =>
        {
            var user = await sender.Send(new GetProfileQuery(UserId(principal)), ct);
            return user is null ? Results.Unauthorized() : Results.Ok(user);
        });
        staff.MapPost("/users/{userId:guid}/revoke-sessions", async (Guid userId, ClaimsPrincipal principal, HttpContext context, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new RevokeUserSessionsCommand(UserId(principal), userId, Ip(context)), ct);
            return Results.NoContent();
        }).RequireAuthorization(AuthPolicies.AdminOnly);

        return api;
    }
}
