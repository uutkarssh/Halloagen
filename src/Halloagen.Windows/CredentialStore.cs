using System.Runtime.InteropServices;
using System.Text;
using Halloagen.Core;
using Halloagen.Security;

namespace Halloagen.Windows;

/// <summary>
/// API keys stored through the Windows Credential Manager (advapi32 CredWrite/CredRead) under the
/// "Halloagen/" target prefix. Keys never touch SQLite, config files, or logs.
/// Falls back to unavailable (with clear errors) on non-Windows systems such as CI macOS runners.
/// </summary>
public sealed class CredentialStore : ISecretStore
{
    private const string Prefix = "Halloagen/provider:";

    public bool IsAvailable => OperatingSystem.IsWindows();

    public Result Save(string slot, string secret)
    {
        if (!IsAvailable) return Result.Failure("credential-manager-unavailable", "Windows Credential Manager is not available on this system.");
        if (string.IsNullOrWhiteSpace(slot)) return Result.Failure("invalid-slot", "Secret slot name must not be empty.");
        if (string.IsNullOrEmpty(secret)) return Result.Failure("empty-secret", "Secret must not be empty.");

        try
        {
            var blob = Encoding.UTF8.GetBytes(secret);
            var target = Prefix + slot;

            var credential = new NativeMethods.CREDENTIAL
            {
                Flags = 0,
                Type = (int)NativeMethods.CRED_TYPE_GENERIC,
                TargetName = Marshal.StringToHGlobalUni(target),
                Comment = IntPtr.Zero,
                CredentialBlob = Marshal.AllocHGlobal(blob.Length),
                CredentialBlobSize = (uint)blob.Length,
                Persist = 2, // CRED_PERSIST_LOCAL_MACHINE
                AttributeCount = 0,
                Attributes = IntPtr.Zero,
                TargetAlias = IntPtr.Zero,
                UserName = Marshal.StringToHGlobalUni("Halloagen"),
            };
            try
            {
                Marshal.Copy(blob, 0, credential.CredentialBlob, blob.Length);
                if (!NativeMethods.CredWriteW(ref credential, 0))
                    return Result.Failure("cred-write-failed", $"Windows rejected the credential (error {Marshal.GetLastWin32Error()}).");
                return Result.Success();
            }
            finally
            {
                Marshal.FreeHGlobal(credential.TargetName);
                Marshal.FreeHGlobal(credential.UserName);
                Marshal.FreeHGlobal(credential.CredentialBlob);
            }
        }
        catch (Exception ex)
        {
            return Result.Failure("cred-exception", "Could not store the secret in Credential Manager: " + ex.Message);
        }
    }

    public string? Load(string slot)
    {
        if (!IsAvailable || string.IsNullOrWhiteSpace(slot)) return null;
        try
        {
            if (!NativeMethods.CredReadW(Prefix + slot, NativeMethods.CRED_TYPE_GENERIC, 0, out var credPtr) || credPtr == IntPtr.Zero)
                return null;
            try
            {
                var credential = Marshal.PtrToStructure<NativeMethods.CREDENTIAL>(credPtr);
                if (credential.CredentialBlobSize == 0 || credential.CredentialBlob == IntPtr.Zero) return null;
                var blob = new byte[credential.CredentialBlobSize];
                Marshal.Copy(credential.CredentialBlob, blob, 0, blob.Length);
                return Encoding.UTF8.GetString(blob);
            }
            finally
            {
                NativeMethods.CredFree(credPtr);
            }
        }
        catch
        {
            return null;
        }
    }

    public Result Delete(string slot)
    {
        if (!IsAvailable) return Result.Failure("credential-manager-unavailable", "Windows Credential Manager is not available on this system.");
        try
        {
            if (!NativeMethods.CredDeleteW(Prefix + slot, NativeMethods.CRED_TYPE_GENERIC, 0))
            {
                var error = Marshal.GetLastWin32Error();
                if (error == 1168) return Result.Success(); // ERROR_NOT_FOUND: already gone, treat as deleted
                return Result.Failure("cred-delete-failed", $"Windows could not delete the credential (error {error}).");
            }
            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure("cred-exception", "Could not delete the secret from Credential Manager: " + ex.Message);
        }
    }

    public bool Exists(string slot) => Load(slot) is not null;

    public string SlotName(string providerId) => "key-" + providerId;
}
