namespace Elvorysa.Api.Auth;
public static class RateLimitPolicies
{
    public const string Auth = AuthSetup.PublicAuthLimit;
    public const string PasswordReset = AuthSetup.ResetLimit;
    public const string TestEmail = "test-email";
}
