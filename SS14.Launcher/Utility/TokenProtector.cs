using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Serilog;

namespace SS14.Launcher.Utility;

/// <summary>
/// Protects account tokens stored in settings.db. DPAPI on Windows, owner-only file access elsewhere.
/// </summary>
public static class TokenProtector
{
    private const string Prefix = "dpapi:";
    private const int CryptProtectUiForbidden = 1;

    public static bool NeedsProtect(string stored) => OperatingSystem.IsWindows() && !stored.StartsWith(Prefix);

    public static string Protect(string token)
    {
        if (!OperatingSystem.IsWindows())
            return token;

        var result = Run(Encoding.UTF8.GetBytes(token), protect: true);
        // Better keep the old behaviour than lose the login.
        return result == null ? token : Prefix + Convert.ToBase64String(result);
    }

    public static string Unprotect(string stored)
    {
        if (!stored.StartsWith(Prefix) || !OperatingSystem.IsWindows())
            return stored;

        var result = Run(Convert.FromBase64String(stored[Prefix.Length..]), protect: false);
        // Fails if the DB was copied from another user: the account just has to log in again.
        return result == null ? "" : Encoding.UTF8.GetString(result);
    }

    public static void RestrictFile(string path)
    {
        if (OperatingSystem.IsWindows() || !File.Exists(path))
            return;

        try
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
        catch (Exception e)
        {
            Log.Warning(e, "Could not restrict permissions of the config database");
        }
    }

    private static byte[]? Run(byte[] data, bool protect)
    {
        var handle = GCHandle.Alloc(data, GCHandleType.Pinned);
        var output = default(Blob);
        try
        {
            var input = new Blob { Size = data.Length, Data = handle.AddrOfPinnedObject() };
            var ok = protect
                ? CryptProtectData(ref input, null, 0, 0, 0, CryptProtectUiForbidden, out output)
                : CryptUnprotectData(ref input, 0, 0, 0, 0, CryptProtectUiForbidden, out output);

            if (!ok)
            {
                Log.Warning("DPAPI failed with error {Error}", Marshal.GetLastWin32Error());
                return null;
            }

            var result = new byte[output.Size];
            Marshal.Copy(output.Data, result, 0, output.Size);
            return result;
        }
        finally
        {
            handle.Free();
            if (output.Data != 0)
                LocalFree(output.Data);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Blob
    {
        public int Size;
        public nint Data;
    }

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptProtectData(ref Blob input, string? description, nint entropy, nint reserved,
        nint prompt, int flags, out Blob output);

    [DllImport("crypt32.dll", SetLastError = true)]
    private static extern bool CryptUnprotectData(ref Blob input, nint description, nint entropy, nint reserved,
        nint prompt, int flags, out Blob output);

    [DllImport("kernel32.dll")]
    private static extern nint LocalFree(nint memory);
}
