using System.Text;
using Foundation;
using Security;

namespace Elvorysa.Mobile.Authentication;

// Device-only Keychain item; access is enforced by iOS rather than a Boolean
// preference. Changing the enrolled biometric set invalidates protected access.
internal static class BiometricCredentialVault
{
    private const string Service="com.elvorysa.mobile.biometric-session.v2";
    private static SecRecord Query()=>new(SecKind.GenericPassword)
    {Service=Service,Account="refresh-credential"};

    public static string Read()
    {
        using var query=Query();
        query.UseOperationPrompt="Unlock your saved ELVORYSA session";
        using var result=SecKeyChain.QueryAsRecord(query,out var status);
        if(status!=SecStatusCode.Success||result?.ValueData is not { } data)
            throw new BiometricRestoreRequiredException();
        return Encoding.UTF8.GetString(data.ToArray());
    }

    public static void Write(string credential)
    {
        // Rotation receives a new refresh token. Replace the old value, never
        // copy it to unprotected storage. Failure requires a fresh sign-in.
        Remove();
        using var policy=new SecAccessControl(SecAccessible.WhenPasscodeSetThisDeviceOnly,
            SecAccessControlCreateFlags.BiometryCurrentSet);
        using var record=Query();
        using var data=NSData.FromArray(Encoding.UTF8.GetBytes(credential));
        record.AccessControl=policy;
        record.ValueData=data;
        if(SecKeyChain.Add(record)!=SecStatusCode.Success)
            throw new InvalidOperationException("Unable to store biometric-protected session.");
    }

    public static void Remove()
    {
        using var query=Query();
        var status=SecKeyChain.Remove(query);
        if(status!=SecStatusCode.Success&&status!=SecStatusCode.ItemNotFound)
            throw new InvalidOperationException("Unable to remove protected session.");
    }
}
