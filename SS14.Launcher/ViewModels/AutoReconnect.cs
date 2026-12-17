using System;
using Avalonia.Threading;
using Splat;
using SS14.Launcher.Localization;
using SS14.Launcher.Models.Data;
using SS14.Launcher.Utility;
using SS14.Launcher.Views;

namespace SS14.Launcher.ViewModels;

/// <summary>
/// Reconnects after a lost connection or a client crash. UI thread only.
/// </summary>
public static class AutoReconnect
{
    private const int MaxAttempts = 20;

    private static IDisposable? _timer;
    private static int _attempts;
    private static MainWindowViewModel? _window;

    /// <summary>Address being retried, null when idle.</summary>
    public static string? Address { get; private set; }

    public static void Attach(MainWindowViewModel window) => _window = window;

    public static void Stop()
    {
        _timer?.Dispose();
        _timer = null;
        Address = null;
        _attempts = 0;
    }

    public static void OnDropped(string address, TimeSpan ranFor)
    {
        // A long session means the server was fine, count attempts again.
        if (ranFor > TimeSpan.FromMinutes(2))
            _attempts = 0;

        Schedule(address);
    }

    public static void Schedule(string address)
    {
        var seconds = Locator.Current.GetRequiredService<DataManager>().GetCVar(CVars.AutoReconnectSeconds);
        if (seconds <= 0 || _attempts >= MaxAttempts)
        {
            Stop();
            return;
        }

        // Do not hammer servers, whatever the config says.
        seconds = Math.Max(seconds, 10);
        _attempts++;
        Address = address;

        NotificationPopup.Show(address,
            LocalizationManager.Instance.GetString("reconnect-pending", ("seconds", seconds)), Stop);

        _timer?.Dispose();
        _timer = DispatcherTimer.RunOnce(() =>
        {
            if (_window != null && Address == address)
                ConnectingViewModel.StartConnect(_window, address, retry: true);
        }, TimeSpan.FromSeconds(seconds));
    }
}
