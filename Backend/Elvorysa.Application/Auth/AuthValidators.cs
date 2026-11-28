using Elvorysa.Contracts;
using FluentValidation;

namespace Elvorysa.Application.Auth;

public static class AuthInput
{
    public static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();
    public static bool ValidEmail(string? email) => !string.IsNullOrWhiteSpace(email) && NormalizeEmail(email).Length <= 254 && System.Net.Mail.MailAddress.TryCreate(email.Trim(), out var parsed) && parsed.Address.Equals(email.Trim(), StringComparison.OrdinalIgnoreCase);
    public static bool ValidPassword(string? password) => password is { Length: >= 12 and <= 128 } && !string.IsNullOrWhiteSpace(password);
    public static bool ValidToken(string? token) => token is { Length: 43 } && token.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');
}

public sealed class RegisterValidator : AbstractValidator<RegisterRequest>
{
    public RegisterValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).Must(AuthInput.ValidEmail).WithMessage("Enter a valid email address.");
        RuleFor(x => x.Password).Must(AuthInput.ValidPassword).WithMessage("Use a password with 12 to 128 characters.");
        RuleFor(x => x.Mobile).MaximumLength(20).Matches(@"^\+?[0-9]{7,15}$").When(x => !string.IsNullOrWhiteSpace(x.Mobile));
    }
}
public sealed class LoginValidator : AbstractValidator<LoginRequest>
{
    public LoginValidator()
    {
        RuleFor(x => x.Email).Must(AuthInput.ValidEmail).WithMessage("Enter a valid email address.");
        RuleFor(x => x.Password).NotEmpty().MaximumLength(128);
    }
}
public sealed class RefreshValidator : AbstractValidator<RefreshTokenRequest>
{
    public RefreshValidator() => RuleFor(x => x.RefreshToken).Must(AuthInput.ValidToken).WithMessage("Invalid refresh token format.");
}
public sealed class ForgotPasswordValidator : AbstractValidator<ForgotPasswordRequest>
{
    public ForgotPasswordValidator() => RuleFor(x => x.Email).Must(AuthInput.ValidEmail).WithMessage("Enter a valid email address.");
}
public sealed class ResetPasswordValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordValidator()
    {
        RuleFor(x => x.Token).Must(AuthInput.ValidToken).WithMessage("Invalid reset token format.");
        RuleFor(x => x.NewPassword).Must(AuthInput.ValidPassword).WithMessage("Use a password with 12 to 128 characters.");
    }
}
