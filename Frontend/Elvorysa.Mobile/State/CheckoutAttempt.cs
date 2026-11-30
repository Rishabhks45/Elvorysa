using Microsoft.Maui.Storage;

namespace Elvorysa.Mobile.State;

// The server uses RequestId as OrderId. Persist only this identifier, never a
// payment credential, address, gift code, or the request body.
public static class CheckoutAttempt
{
    private static string Key(Guid customer) => "elvorysa.checkout.pending.v1." + customer.ToString("N");
    public static Guid? Read(Guid customer) => Guid.TryParse(Preferences.Default.Get(Key(customer), ""), out var id) && id != Guid.Empty ? id : null;
    public static Guid GetOrCreate(Guid customer)
    {
        var id = Read(customer) ?? Guid.NewGuid();
        Preferences.Default.Set(Key(customer), id.ToString("D"));
        return id;
    }
    public static void Clear(Guid customer, Guid id)
    {
        if (Read(customer) == id) Preferences.Default.Remove(Key(customer));
    }
}
