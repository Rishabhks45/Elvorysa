using System.Text.Json;
using Microsoft.Maui.Storage;
namespace Elvorysa.Mobile.State;

// Bounded, non-credential cache. Never store private address, payment, or auth data.
public static class LocalCatalogCache
{
    private const int MaxJson = 300000;
    public static T[] Read<T>(string key, int limit)
    {
        try
        {
            var value = Preferences.Default.Get(key, "");
            if (value.Length == 0 || value.Length > MaxJson) return [];
            return (JsonSerializer.Deserialize<T[]>(value) ?? []).Take(limit).ToArray();
        }
        catch (Exception) { return []; }
    }
    public static void Write<T>(string key, IEnumerable<T> data) => TryWrite(key, data);
    public static bool TryWrite<T>(string key, IEnumerable<T> data)
    {
        try
        {
            var value = JsonSerializer.Serialize(data);
            if (value.Length > MaxJson) return false;
            Preferences.Default.Set(key, value);
            return true;
        }
        catch (Exception) { return false; }
    }
    public static void Remove(string key) { try { Preferences.Default.Remove(key); } catch (Exception) { } }
}
