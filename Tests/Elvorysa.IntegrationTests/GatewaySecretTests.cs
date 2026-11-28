using System.Security.Cryptography;
using Elvorysa.Application.Payments;
using Elvorysa.Infrastructure.Payments;
using Microsoft.Extensions.Configuration;
using Xunit;
namespace Elvorysa.IntegrationTests;
public sealed class GatewaySecretTests
{
    private static GatewaySecretProtector Create() => new(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> { ["PaymentSecrets:EncryptionKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)) }).Build());
    [Fact] public void CiphertextIsRandomAndRoundTrips()
    {
        var p = Create(); var a = p.Protect("test-only", "Test:api"); var b = p.Protect("test-only", "Test:api");
        Assert.NotEqual(a,b); Assert.DoesNotContain("test-only",a); Assert.Equal("test-only",p.Unprotect(a,"Test:api"));
    }
    [Fact] public void ContextAndKeyAreBound()
    {
        var p = Create(); var a = p.Protect("test-only", "Test:api");
        Assert.Throws<GatewayConfigurationException>(() => p.Unprotect(a,"Live:api"));
        Assert.Throws<GatewayConfigurationException>(() => Create().Unprotect(a,"Test:api"));
    }
    [Fact] public void MissingKeyFailsClosed() => Assert.Throws<GatewayConfigurationException>(() => new GatewaySecretProtector(new ConfigurationBuilder().Build()).Protect("test-only","Test:api"));
}
