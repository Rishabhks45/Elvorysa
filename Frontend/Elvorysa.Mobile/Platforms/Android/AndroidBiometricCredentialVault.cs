using System.Runtime.Versioning;
using System.Text;
using Android.Content;
using Android.Hardware.Biometrics;
using Android.OS;
using Android.Security.Keystore;
using Java.Security;
using Java.Security.Spec;
using Javax.Crypto;
using Javax.Crypto.Spec;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;

namespace Elvorysa.Mobile.Authentication;

// Public-key encryption permits rotation without a new prompt. The private
// key requires a strong biometric for every decryption operation.
[SupportedOSPlatform("android30.0")]
internal static class AndroidBiometricCredentialVault
{
    private const string Alias="elvorysa.customer.biometric.v2";
    private const string Ciphertext="elvorysa.customer.biometric.ciphertext.v2";
    private const string Transformation="RSA/ECB/OAEPWithSHA-256AndMGF1Padding";
    private const int StrongBiometric=15;
    private static KeyStore Store()
    {
        var store=KeyStore.GetInstance("AndroidKeyStore")??throw new InvalidOperationException("Keystore unavailable.");
        store.Load(null,null);
        return store;
    }
    private static OAEPParameterSpec Parameters()=>new("SHA-256","MGF1",MGF1ParameterSpec.Sha1,new PSource.PSpecified(Array.Empty<byte>()));
    public static void Write(string credential,bool create)
    {
        using var store=Store();
        if(!store.ContainsAlias(Alias))
        {
            if(!create)throw new InvalidOperationException("Protected session key missing.");
            using var generator=KeyPairGenerator.GetInstance("RSA","AndroidKeyStore");
            using var builder=new KeyGenParameterSpec.Builder(Alias,KeyStorePurpose.Decrypt);
            using var spec=builder.SetKeySize(2048)
                .SetDigests(new[]{"SHA-256"})
                .SetEncryptionPaddings(new[]{"OAEPPadding"})
                .SetUserAuthenticationRequired(true)
                .SetUserAuthenticationParameters(0,2)
                .SetInvalidatedByBiometricEnrollment(true).Build();
            generator.Initialize(spec);
            using var pair=generator.GenerateKeyPair();
        }
        using var certificate=store.GetCertificate(Alias)??throw new InvalidOperationException("Protected session key missing.");
        using var key=certificate.PublicKey??throw new InvalidOperationException("Public key missing.");
        using var encoded=new X509EncodedKeySpec(key.GetEncoded());
        using var factory=KeyFactory.GetInstance("RSA");
        using var publicKey=factory.GeneratePublic(encoded);
        using var parameters=Parameters();
        using var cipher=Cipher.GetInstance(Transformation);
        cipher.Init(CipherMode.EncryptMode,publicKey,parameters);
        var bytes=Encoding.UTF8.GetBytes(credential);
        try
        {
            if(bytes.Length>190)throw new InvalidOperationException("Refresh credential exceeds supported length.");
            Preferences.Default.Set(Ciphertext,Convert.ToBase64String(cipher.DoFinal(bytes)));
        }
        finally{System.Security.Cryptography.CryptographicOperations.ZeroMemory(bytes);}
    }
    public static Task<string> ReadAsync()=>MainThread.InvokeOnMainThreadAsync(async ()=>
    {
        try
        {
            var activity=Platform.CurrentActivity??throw new BiometricRestoreRequiredException();
            var text=Preferences.Default.Get(Ciphertext,"");
            if(string.IsNullOrWhiteSpace(text))throw new BiometricRestoreRequiredException();
            var encrypted=Convert.FromBase64String(text);
            if(encrypted.Length!=256)throw new BiometricRestoreRequiredException();
            using var store=Store();
            using var key=store.GetKey(Alias,null)??throw new BiometricRestoreRequiredException();
            using var parameters=Parameters();
            using var cipher=Cipher.GetInstance(Transformation);
            cipher.Init(CipherMode.DecryptMode,key,parameters);
            var executor=activity.MainExecutor??throw new BiometricRestoreRequiredException();
            using var cancel=new CancellationSignal();
            var result=new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            using var callback=new Callback(result,encrypted);
            using var dismiss=new Dismiss(result,cancel);
            using var prompt=new BiometricPrompt.Builder(activity)
                .SetTitle("Unlock ELVORYSA").SetSubtitle("Confirm your enrolled biometric")
                .SetAllowedAuthenticators(StrongBiometric)
                .SetNegativeButton("Cancel",executor,dismiss).Build();
            using var crypto=new BiometricPrompt.CryptoObject(cipher);
            prompt.Authenticate(crypto,cancel,executor,callback);
            try{return await result.Task.WaitAsync(TimeSpan.FromSeconds(90));}
            finally{if(!result.Task.IsCompleted)cancel.Cancel();}
        }
        catch(BiometricRestoreRequiredException){throw;}
        catch(Exception){throw new BiometricRestoreRequiredException();}
    });
    private sealed class Callback(TaskCompletionSource<string> result,byte[] encrypted):BiometricPrompt.AuthenticationCallback
    {
        public override void OnAuthenticationSucceeded(BiometricPrompt.AuthenticationResult? authentication)
        {
            try
            {
                var cipher=authentication?.CryptoObject?.Cipher??throw new BiometricRestoreRequiredException();
                var bytes=cipher.DoFinal(encrypted);
                try{result.TrySetResult(Encoding.UTF8.GetString(bytes));}
                finally{System.Security.Cryptography.CryptographicOperations.ZeroMemory(bytes);}
            }
            catch(Exception){result.TrySetException(new BiometricRestoreRequiredException());}
        }
        public override void OnAuthenticationError(BiometricErrorCode errorCode,Java.Lang.ICharSequence? errString)=>
            result.TrySetException(new BiometricRestoreRequiredException());
    }
    private sealed class Dismiss(TaskCompletionSource<string> result,CancellationSignal cancellation):Java.Lang.Object,IDialogInterfaceOnClickListener
    {
        public void OnClick(IDialogInterface? dialog,int which)
        {result.TrySetException(new BiometricRestoreRequiredException());cancellation.Cancel();}
    }
    public static void Remove()
    {
        Preferences.Default.Remove(Ciphertext);
        using var store=Store();
        if(store.ContainsAlias(Alias))store.DeleteEntry(Alias);
    }
}
