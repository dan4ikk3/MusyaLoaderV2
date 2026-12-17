using System;
using SS14.Launcher.Models.ServerStatus;

namespace SS14.Launcher.ViewModels.MainWindowTabs;

/// <summary>
/// Column sort shared by the server list and favorites. UI thread changes it.
/// </summary>
public static class ServerSort
{
    public static (string? Column, bool Reversed) State { get; private set; }

    public static event Action? Changed;

    // Click: sort, second click: reverse, third click: default order.
    public static void Toggle(string column)
    {
        State = State.Column != column ? (column, false)
            : !State.Reversed ? (column, true)
            : (null, false);
        Changed?.Invoke();
    }

    public static int Compare((string? Column, bool Reversed) state, ServerStatusData x, ServerStatusData y)
    {
        var res = state.Column switch
        {
            "name" => string.Compare(x.Name, y.Name, StringComparison.CurrentCultureIgnoreCase),
            "mode" => string.Compare(x.PresetName, y.PresetName, StringComparison.CurrentCultureIgnoreCase),
            "map" => string.Compare(x.MapName, y.MapName, StringComparison.CurrentCultureIgnoreCase),
            "ping" => (x.Ping ?? TimeSpan.MaxValue).CompareTo(y.Ping ?? TimeSpan.MaxValue),
            // Newest round first.
            "time" => Nullable.Compare(y.RoundStartTime, x.RoundStartTime),
            "players" => y.PlayerCount.CompareTo(x.PlayerCount),
            _ => 0
        };
        return state.Reversed ? -res : res;
    }
}
