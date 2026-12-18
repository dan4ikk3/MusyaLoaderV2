using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Splat;
using SS14.Launcher.Localization;
using SS14.Launcher.Models;
using SS14.Launcher.Models.Data;
using SS14.Launcher.Models.ServerStatus;
using SS14.Launcher.Utility;
using SS14.Launcher.ViewModels.MainWindowTabs;

namespace SS14.Launcher.Views.MainWindowTabs;

/// <summary>
/// Small info panels above the favorites. Each one is switched on and off in the options.
/// </summary>
public sealed class WidgetBar : UserControl
{
    private DispatcherTimer? _timer;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Rebuild();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _timer.Tick += OnTick;
        _timer.Start();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        if (_timer != null)
        {
            _timer.Tick -= OnTick;
            _timer.Stop();
            _timer = null;
        }
    }

    private void OnTick(object? sender, EventArgs e) => Rebuild();

    private static IBrush Resource(string key, string fallback) =>
        Application.Current?.TryFindResource(key, out var value) == true && value is IBrush brush
            ? brush
            : new SolidColorBrush(Color.Parse(fallback));

    private static string Duration(double seconds)
    {
        var time = TimeSpan.FromSeconds(Math.Round(seconds / 60) * 60);
        return $"{(int) time.TotalHours}:{time.Minutes:00}";
    }

    private static Border Widget(string value, string label, IBrush accent, Control? extra = null)
    {
        var stack = new StackPanel { Spacing = 1 };
        stack.Children.Add(new TextBlock { Text = value, FontSize = 20, FontWeight = FontWeight.Bold });
        stack.Children.Add(new TextBlock { Text = label.ToUpperInvariant(), FontSize = 10, Foreground = accent });
        if (extra != null)
            stack.Children.Add(extra);

        return new Border
        {
            Background = new SolidColorBrush(Color.Parse("#99000000")),
            BorderBrush = accent,
            BorderThickness = new Thickness(3, 0, 0, 1),
            Padding = new Thickness(10, 5),
            Margin = new Thickness(0, 0, 8, 6),
            MinWidth = 110,
            Child = stack
        };
    }

    private void Rebuild()
    {
        try
        {
            BuildWidgets();
        }
        catch (Exception e)
        {
            Serilog.Log.Warning(e, "Could not build the widgets");
        }
    }

    private void BuildWidgets()
    {
        var cfg = Locator.Current.GetRequiredService<DataManager>();
        var loc = LocalizationManager.Instance;
        var primary = Resource("HudPrimaryBrush", "#5EF6FF");
        var secondary = Resource("HudSecondaryBrush", "#FF5A5F");
        var panel = new WrapPanel { Margin = new Thickness(4, 4, 4, 0) };

        if (cfg.GetCVar(CVars.WidgetClock))
        {
            var now = DateTime.Now;
            panel.Children.Add(Widget(now.ToString("HH:mm"), now.ToString("ddd, d MMM"), primary));
        }

        if (cfg.GetCVar(CVars.WidgetPlaytime))
        {
            var sessions = PlayStats.Current.Sessions;
            var today = DateTime.Now.Date;
            var week = today.AddDays(-6);
            panel.Children.Add(Widget(
                Duration(sessions.Where(s => s.Start.ToLocalTime().Date == today).Sum(s => s.Seconds)),
                loc.GetString("widget-today"), secondary));
            panel.Children.Add(Widget(
                Duration(sessions.Where(s => s.Start.ToLocalTime().Date >= week).Sum(s => s.Seconds)),
                loc.GetString("widget-week"), secondary));
        }

        if (cfg.GetCVar(CVars.WidgetOnline))
        {
            // The status cache belongs to the home page view model, it is not a registered service.
            if (DataContext is HomePageViewModel { StatusCache: { } cache })
            {
                var online = cfg.FavoriteServers.Items
                    .Select(f => cache.GetStatusFor(f.Address))
                    .Where(d => d.Status == ServerStatusCode.Online)
                    .ToList();
                panel.Children.Add(Widget(online.Sum(d => d.PlayerCount).ToString(),
                    loc.GetString("widget-online", ("servers", online.Count)), primary));
            }
        }

        if (cfg.GetCVar(CVars.WidgetMemory))
        {
            var clean = new Button
            {
                Content = loc.GetString("widget-clean"),
                Padding = new Thickness(6, 1),
                Margin = new Thickness(0, 3, 0, 0)
            };
            clean.Click += (_, _) =>
            {
                TrimMemory();
                Rebuild();
            };
            panel.Children.Add(Widget($"{Environment.WorkingSet / 1048576} MB",
                loc.GetString("widget-memory"), secondary, clean));
        }

        Content = panel;
    }

    private static void TrimMemory()
    {
        GC.Collect(2, GCCollectionMode.Forced, true, true);
        GC.WaitForPendingFinalizers();

        if (OperatingSystem.IsWindows())
        {
            using var process = Process.GetCurrentProcess();
            SetProcessWorkingSetSize(process.Handle, -1, -1);
        }
    }

    [DllImport("kernel32.dll")]
    private static extern bool SetProcessWorkingSetSize(nint process, nint min, nint max);
}
