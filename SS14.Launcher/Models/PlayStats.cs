using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Serilog;
using SS14.Launcher.Utility;

namespace SS14.Launcher.Models;

/// <summary>
/// Personal play history. Lives only in stats.json on this computer, nothing is sent anywhere. UI thread only.
/// </summary>
public static class PlayStats
{
    public sealed record Session(string Address, DateTime Start, double Seconds);
    public sealed record Sample(DateTime Time, int Players);

    public sealed class Data
    {
        public List<Session> Sessions { get; set; } = new();
        public Dictionary<string, List<Sample>> Online { get; set; } = new();
        public Dictionary<string, string> Notes { get; set; } = new();

        /// <summary>Set once the file fails the signature check, and stays set.</summary>
        public bool Edited { get; set; }
    }

    // Stops casual editing only: whoever reads the source can sign a forged file.
    private static string Sign(string json)
    {
        var key = Encoding.UTF8.GetBytes("MusyaLoader.stats:" + Environment.MachineName);
        return Convert.ToHexString(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(json)));
    }

    private static string FilePath => Path.Combine(LauncherPaths.DirUserData, "stats.json");
    private static Data? _data;

    public static Data Current => _data ??= Load();

    public static void AddSession(string address, TimeSpan length)
    {
        Current.Sessions.Add(new Session(address, DateTime.UtcNow - length, length.TotalSeconds));
        Save();
    }

    public static void AddSample(string address, int players)
    {
        if (!Current.Online.TryGetValue(address, out var list))
            Current.Online[address] = list = new List<Sample>();

        list.Add(new Sample(DateTime.UtcNow, players));
        list.RemoveAll(s => s.Time < DateTime.UtcNow.AddDays(-7));
    }

    public static void Save()
    {
        try
        {
            // Write to a temporary file so a crash cannot leave half a history.
            var temp = FilePath + ".tmp";
            var json = JsonSerializer.Serialize(Current);
            // Additionally encrypted on Windows.
            File.WriteAllText(temp, TokenProtector.Protect(Sign(json) + "\n" + json));
            File.Move(temp, FilePath, true);
        }
        catch (Exception e)
        {
            Log.Warning(e, "Could not save play statistics");
        }
    }

    private static Data Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var text = TokenProtector.Unprotect(File.ReadAllText(FilePath));
                var split = text.IndexOf('\n');
                var signed = split > 0 && !text.StartsWith('{');
                var json = signed ? text[(split + 1)..] : text;

                // Empty means Windows could not decrypt it: keep a copy instead of losing it.
                if (json.Length == 0)
                    throw new InvalidDataException("stats.json could not be decrypted");

                var data = JsonSerializer.Deserialize<Data>(json) ?? new Data();
                if (!signed || text[..split] != Sign(json))
                    data.Edited = true;

                return data;
            }
        }
        catch (Exception e)
        {
            Log.Warning(e, "Could not read play statistics");
            // Keep the unreadable file instead of overwriting it.
            File.Copy(FilePath, FilePath + ".bad", true);
        }

        return new Data();
    }
}
