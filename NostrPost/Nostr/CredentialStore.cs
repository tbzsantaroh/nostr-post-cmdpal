using System.Runtime.InteropServices;
using System.Text;

namespace NostrPost.Nostr;

// Windows 資格情報マネージャー (Credential Manager) に秘密鍵を保存する。
// nos (PlebOne/nos) が使っているのと同じ置き場所。平文ファイルには書かない。
internal static class CredentialStore
{
    private const string TargetName = "NostrPostCmdPal/nsec";
    private const int CredTypeGeneric = 1;
    private const int CredPersistLocalMachine = 2;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct Credential
    {
        public int Flags;
        public int Type;
        public string TargetName;
        public string? Comment;
        public long LastWritten;
        public int CredentialBlobSize;
        public IntPtr CredentialBlob;
        public int Persist;
        public int AttributeCount;
        public IntPtr Attributes;
        public string? TargetAlias;
        public string UserName;
    }

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredWrite(ref Credential credential, int flags);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredRead(string targetName, int type, int flags, out IntPtr credentialPtr);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredDelete(string targetName, int type, int flags);

    [DllImport("advapi32.dll")]
    private static extern void CredFree(IntPtr buffer);

    public static bool SaveSecretKey(byte[] secretKey)
    {
        var blob = Marshal.AllocHGlobal(secretKey.Length);
        try
        {
            Marshal.Copy(secretKey, 0, blob, secretKey.Length);
            var credential = new Credential
            {
                Type = CredTypeGeneric,
                TargetName = TargetName,
                CredentialBlobSize = secretKey.Length,
                CredentialBlob = blob,
                Persist = CredPersistLocalMachine,
                UserName = "nostr",
            };
            return CredWrite(ref credential, 0);
        }
        finally
        {
            Marshal.FreeHGlobal(blob);
        }
    }

    public static byte[]? LoadSecretKey()
    {
        if (!CredRead(TargetName, CredTypeGeneric, 0, out var ptr))
        {
            return null;
        }

        try
        {
            var credential = Marshal.PtrToStructure<Credential>(ptr);
            if (credential.CredentialBlobSize != 32)
            {
                return null;
            }

            var key = new byte[32];
            Marshal.Copy(credential.CredentialBlob, key, 0, 32);
            return key;
        }
        finally
        {
            CredFree(ptr);
        }
    }

    public static bool HasSecretKey()
    {
        var key = LoadSecretKey();
        if (key is null)
        {
            return false;
        }

        Array.Clear(key);
        return true;
    }

    public static bool DeleteSecretKey() => CredDelete(TargetName, CredTypeGeneric, 0);
}
