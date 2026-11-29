using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Elvorysa.Application.Auth;
using Elvorysa.Contracts;
using Elvorysa.Domain.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;
using Role = Elvorysa.Domain.Identity.UserRole;

namespace Elvorysa.IntegrationTests;

public sealed class CustomerAccountEndpointTests(AuthTestFactory factory) : IClassFixture<AuthTestFactory>
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CreateAndEditForwardTheCustomerAndAddressAndReturnTheUpdatedList(bool edit)
    {
        var account = new RecordingAccount();
        using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ICustomerAccount>();
            services.AddSingleton<ICustomerAccount>(account);
        }));
        using var client = host.CreateClient();
        var now = DateTimeOffset.UtcNow;
        var user = new User { Id = AuthTestFactory.UserId, Role = Role.Customer };
        var token = host.Services.GetRequiredService<IAuthTokenIssuer>()
            .Issue(user, AuthTestFactory.SessionId, now, now.AddDays(7)).Token;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        const string path = "/api/v1/customer/account/addresses";
        var addressId = Guid.NewGuid();
        var input = new AddressInput("Shipping", "Test User", "9876543210", "12 Market Road",
            "Floor 2", "Pune", "Maharashtra", "411001", true);
        using var saved = edit
            ? await client.PutAsJsonAsync($"{path}/{addressId}", input)
            : await client.PostAsJsonAsync(path, input);

        var address = await ReadAddress(saved);
        var write = Assert.Single(account.Writes);
        Assert.Equal(user.Id, write.Actor);
        Assert.Equal(edit ? (Guid?)addressId : null, write.Id);
        Assert.Equal(input, write.Input);
        Assert.Equal(edit ? addressId : account.GeneratedId, address.Id);
        Assert.Equal(input.AddressLine1, address.AddressLine1);

        using var listed = await client.GetAsync(path);
        Assert.Equal(address, await ReadAddress(listed));
        Assert.Equal(user.Id, Assert.Single(account.Reads));
        Assert.Single(account.Writes);
    }

    private static async Task<AddressDto> ReadAddress(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var envelope = await response.Content.ReadFromJsonAsync<ApiResponse<AddressDto[]>>();
        Assert.NotNull(envelope);
        Assert.True(envelope.Success);
        Assert.NotNull(envelope.Data);
        return Assert.Single(envelope.Data);
    }

    private sealed class RecordingAccount : ICustomerAccount
    {
        public Guid GeneratedId { get; } = Guid.NewGuid();
        public List<Guid> Reads { get; } = [];
        public List<(Guid Actor, Guid? Id, AddressInput Input)> Writes { get; } = [];
        private IReadOnlyList<AddressDto> addresses = [];

        public Task<IReadOnlyList<AddressDto>> Addresses(Guid actor, CancellationToken ct)
        {
            Reads.Add(actor);
            return Task.FromResult(addresses);
        }

        public Task<IReadOnlyList<AddressDto>> SaveAddress(Guid actor, Guid? id, AddressInput input, CancellationToken ct)
        {
            Writes.Add((actor, id, input));
            addresses = [new AddressDto(id ?? GeneratedId, input.Type, input.FullName, input.Mobile,
                input.AddressLine1, input.AddressLine2, input.City, input.State, input.PostalCode, input.IsDefault)];
            return Task.FromResult(addresses);
        }

        public Task<UserProfileDto> Profile(Guid actor, CancellationToken ct) => throw new NotSupportedException();
        public Task<UserProfileDto> Update(Guid actor, UpdateProfileRequest input, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<AddressDto>> RemoveAddress(Guid actor, Guid id, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<AddressDto>> DefaultAddress(Guid actor, Guid id, CancellationToken ct) => throw new NotSupportedException();
    }
}
