using Elvorysa.Application.Auth;
using Elvorysa.Domain.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Elvorysa.Infrastructure.Auth;

public sealed class PasswordService : IPasswordService
{
    private readonly PasswordHasher<User> _hasher = new(Options.Create(new PasswordHasherOptions { IterationCount = 210_000 }));
    private readonly User _dummyUser = new();
    private readonly string _dummyHash;
    public PasswordService() => _dummyHash = _hasher.HashPassword(_dummyUser, Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)));
    public string Hash(User user, string password) => _hasher.HashPassword(user, password);
    public bool Verify(User user, string password, out bool rehashNeeded)
    {
        var result = PasswordVerificationResult.Failed;
        try { result = _hasher.VerifyHashedPassword(user, user.PasswordHash, password); }
        catch (FormatException) { }
        rehashNeeded = result == PasswordVerificationResult.SuccessRehashNeeded;
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
    public void VerifyDummy(string password) => _ = _hasher.VerifyHashedPassword(_dummyUser, _dummyHash, password);
}
