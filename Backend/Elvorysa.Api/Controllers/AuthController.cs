using Elvorysa.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Elvorysa.Application.Auth;
using Elvorysa.Api.Auth;
using Microsoft.AspNetCore.RateLimiting;

namespace Elvorysa.Api.Controllers;

[Route("api/v1/auth")]
[Authorize]
public sealed class AuthController(ISender sender) : ApiControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ApiResponse<AuthResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        await ValidateAsync(request, cancellationToken);
        var result = await sender.Send(new RegisterCommand(request, Ip), cancellationToken);
        return SessionResult(result, "Registration successful.");
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ApiResponse<AuthResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        await ValidateAsync(request, cancellationToken);
        var result = await sender.Send(new LoginCommand(request, Ip), cancellationToken);
        return SessionResult(result, "Login successful.");
    }

    [HttpPost("refresh-token")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ApiResponse<AuthResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> RefreshToken([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        await ValidateAsync(request, cancellationToken);
        var result = await sender.Send(new RefreshCommand(request, Ip), cancellationToken);
        return SessionResult(result, "Token refreshed successfully.");
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.PasswordReset)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType<ApiResponse<MessageResponse>>(StatusCodes.Status202Accepted)]
    public async Task<ActionResult<ApiResponse<MessageResponse>>> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        await ValidateAsync(request, cancellationToken);
        var result = await sender.Send(new ForgotPasswordCommand(request), cancellationToken);
        if (result.Status == AuthStatus.Unavailable) return ApiError(503, "Password reset delivery is not configured.");
        const string message = "If the account is eligible, a password reset link will be sent.";
        return Accepted(ApiResponse<MessageResponse>.Ok(new(message), message));
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.PasswordReset)]
    [ProducesResponseType<ApiResponse<MessageResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<MessageResponse>>> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await ValidateAsync(request, cancellationToken);
        var result = await sender.Send(new ResetPasswordCommand(request), cancellationToken);
        if (result.Status != AuthStatus.Success) return ApiError(400, "Invalid or expired reset link.");
        return ApiOk(new MessageResponse("Password updated. Sign in again."), "Password updated. Sign in again.");
    }

    [HttpGet("me")]
    [ProducesResponseType<ApiResponse<UserProfileDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<UserProfileDto>>> Me(CancellationToken cancellationToken)
    {
        var profile = await sender.Send(new GetProfileQuery(Actor), cancellationToken);
        if (profile is null) return ApiError(401, "Invalid session.");
        return ApiOk(profile);
    }

    [HttpPost("logout")]
    [ProducesResponseType<object>(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await sender.Send(new LogoutCommand(Actor, SessionId, Ip), cancellationToken);
        return NoContent();
    }

    [HttpPost("logout-all")]
    [ProducesResponseType<object>(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> LogoutAll(CancellationToken cancellationToken)
    {
        await sender.Send(new LogoutCommand(Actor, SessionId, Ip, true), cancellationToken);
        return NoContent();
    }

    private ActionResult<ApiResponse<AuthResponse>> SessionResult(AuthResult result, string message)
    {
        if (result.Status == AuthStatus.Success && result.Session is not null) return ApiOk(result.Session, message);
        if (result.Status == AuthStatus.Conflict) return ApiError(409, "Unable to register this email.");
        return ApiError(401, "Invalid credentials or session.");
    }
}
