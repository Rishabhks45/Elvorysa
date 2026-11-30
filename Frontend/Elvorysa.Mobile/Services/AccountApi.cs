using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Elvorysa.ApiClient;
using Elvorysa.Contracts;
using Elvorysa.Mobile.Authentication;

namespace Elvorysa.Mobile.Services;

public sealed class AccountApi(HttpClient http, CustomerSession session)
{
    private const string Account = "api/v1/customer/account";
    public Task<CustomerAccountDto> Profile(SessionIdentity owner, CancellationToken ct) =>
        Send<CustomerAccountDto>(owner, HttpMethod.Get, Account, null, ct);
    public Task<CustomerAccountDto> Update(SessionIdentity owner, UpdateProfileRequest input, CancellationToken ct) =>
        Send<CustomerAccountDto>(owner, HttpMethod.Put, Account, input, ct);
    public Task<CustomerAccountDto> UploadAvatar(SessionIdentity owner, byte[] png, CancellationToken ct) =>
        Send<CustomerAccountDto>(owner, HttpMethod.Put, Account + "/avatar", new AvatarUploadRequest(png), ct);
    public Task<CustomerAccountDto> RemoveAvatar(SessionIdentity owner, CancellationToken ct) =>
        Send<CustomerAccountDto>(owner, HttpMethod.Delete, Account + "/avatar", null, ct);
    public async Task<byte[]?> Avatar(SessionIdentity owner, CancellationToken ct)
    {
        using var request = await Request(owner, HttpMethod.Get, Account + "/avatar", null, ct);
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            await session.RejectAccessTokenAsync(owner, request.Headers.Authorization?.Parameter);
        Check(owner);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentType?.MediaType != "image/png")
            throw new InvalidDataException("Unexpected avatar format.");
        if (response.Content.Headers.ContentLength > 1024 * 1024) throw new InvalidDataException("Avatar too large.");
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var result = new MemoryStream();
        var buffer = new byte[8192];
        int count;
        while ((count = await stream.ReadAsync(buffer, ct)) > 0)
        {
            if (result.Length + count > 1024 * 1024) throw new InvalidDataException("Avatar too large.");
            result.Write(buffer, 0, count);
        }
        Check(owner);
        return result.ToArray();
    }
    public Task<AddressDto[]> Addresses(SessionIdentity owner, CancellationToken ct) =>
        Send<AddressDto[]>(owner, HttpMethod.Get, Account + "/addresses", null, ct);
    public Task<AddressDto[]> SaveAddress(SessionIdentity owner, Guid? id, AddressInput input, CancellationToken ct) =>
        Send<AddressDto[]>(owner, id.HasValue ? HttpMethod.Put : HttpMethod.Post, Account + "/addresses" + (id is Guid key ? $"/{key:D}" : ""), input, ct);
    public Task<AddressDto[]> DeleteAddress(SessionIdentity owner, Guid id, CancellationToken ct) =>
        Send<AddressDto[]>(owner, HttpMethod.Delete, Account + $"/addresses/{id:D}", null, ct);
    public Task<AddressDto[]> DefaultAddress(SessionIdentity owner, Guid id, CancellationToken ct) =>
        Send<AddressDto[]>(owner, HttpMethod.Put, Account + $"/addresses/{id:D}/default", null, ct);
    public Task<CustomerRewardsDto> Rewards(SessionIdentity owner, CancellationToken ct) =>
        Send<CustomerRewardsDto>(owner, HttpMethod.Get, "api/v1/customer/rewards", null, ct);
    public Task<PageResult<RewardHistoryDto>> History(SessionIdentity owner, int page, CancellationToken ct) =>
        Send<PageResult<RewardHistoryDto>>(owner, HttpMethod.Get, $"api/v1/customer/rewards/history?page={page}&pageSize=24", null, ct);
    public Task<CartReminderPreference> Reminders(SessionIdentity owner, CancellationToken ct) =>
        Send<CartReminderPreference>(owner, HttpMethod.Get, "api/v1/customer/cart-reminders", null, ct);
    public Task<CartReminderPreference> SaveReminders(SessionIdentity owner, bool enabled, CancellationToken ct) =>
        Send<CartReminderPreference>(owner, HttpMethod.Put, "api/v1/customer/cart-reminders", new CartReminderPreference(enabled), ct);
    public Task<PublicStoreSettings> Store(CancellationToken ct) => http.GetDataAsync<PublicStoreSettings>("api/v1/store-settings", ct);
    private void Check(SessionIdentity owner)
    {
        if (!ReferenceEquals(owner, session.Identity)) throw new HttpRequestException("Session changed.", null, HttpStatusCode.Unauthorized);
    }
    private async Task<HttpRequestMessage> Request(SessionIdentity owner, HttpMethod method, string path, object? data, CancellationToken ct)
    {
        var token = await session.GetAccessTokenAsync(ct, owner);
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (data is not null) request.Content = JsonContent.Create(data);
        return request;
    }
    private async Task<T> Send<T>(SessionIdentity owner, HttpMethod method, string path, object? data, CancellationToken ct)
    {
        using var request = await Request(owner, method, path, data, ct);
        using var response = await http.SendAsync(request, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            await session.RejectAccessTokenAsync(owner, request.Headers.Authorization?.Parameter);
        var value = await response.ReadDataAsync<T>(ct);
        Check(owner);
        return value;
    }
}
