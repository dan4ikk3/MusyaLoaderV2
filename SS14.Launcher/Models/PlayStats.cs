using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Serilog;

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
            File.WriteAllText(temp, JsonSerializer.Serialize(Current));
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
                return JsonSerializer.Deserialize<Data>(File.ReadAllText(FilePath)) ?? new Data();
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
