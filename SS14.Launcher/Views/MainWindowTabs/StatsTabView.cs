using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Dapper;
using Serilog;
using Splat;
using SS14.Launcher.Localization;
using SS14.Launcher.Models;
using SS14.Launcher.Models.ContentManagement;
using SS14.Launcher.Models.Data;
using SS14.Launcher.Utility;
using SS14.Launcher.ViewModels.MainWindowTabs;

namespace SS14.Launcher.Views.MainWindowTabs;

/// <summary>
/// Server list on the left, overview or one server's details on the right.
/// </summary>
public sealed class StatsTabView : UserControl
{
    private static readonly IBrush Accent = new SolidColorBrush(Color.Parse("#FF5A5F"));
    private static readonly IBrush Info = new SolidColorBrush(Color.Parse("#5EF6FF"));
    private static readonly IBrush Panel = new SolidColorBrush(Color.Parse("#66000000"));

    private StatsTabViewModel? _vm;
    private bool _attached;

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        Unsubscribe();
        _vm = DataContext as StatsTabViewModel;
        if (_attached)
            Subscribe();
    }

    // A new view is built on every tab switch: unsubscribe, or the view model keeps all of them alive.
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _attached = true;
        Subscribe();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _attached = false;
        Unsubscribe();
    }

    private void Subscribe()
    {
        Unsubscribe();
        if (_vm != null)
            _vm.Changed += Rebuild;
        Rebuild();
    }

    private void Unsubscribe()
    {
        if (_vm != null)
            _vm.Changed -= Rebuild;
    }

    private static string L(string key) => LocalizationManager.Instance.GetString(key);

    // h:mm, exact to the minute.
    private static string Duration(double seconds)
    {
        var time = TimeSpan.FromSeconds(Math.Round(seconds / 60) * 60);
        return $"{(int) time.TotalHours}:{time.Minutes:00}";
    }

    private static string ServerName(string address)
    {
        var favorite = Locator.Current.GetRequiredService<DataManager>().FavoriteServers.Items
            .FirstOrDefault(f => f.Address == address);
        return favorite?.Name ?? address;
    }

    private void Rebuild()
    {
        if (_vm == null)
            return;

        var data = PlayStats.Current;
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("260,*"), Margin = new Thickness(8) };

        var list = new StackPanel { Spacing = 4 };
        list.Children.Add(ServerButton(L("stats-overview"), null));
        var addresses = data.Sessions.Select(s => s.Address)
            .Concat(data.Online.Keys)
            .Distinct()
            .OrderByDescending(a => data.Sessions.Where(s => s.Address == a).Sum(s => s.Seconds));
        foreach (var address in addresses)
            list.Children.Add(ServerButton(ServerName(address), address));
        grid.Children.Add(new ScrollViewer { Content = list });

        var details = new StackPanel { Spacing = 10, Margin = new Thickness(16, 0, 8, 0) };
        Build(details, data, _vm.Address);
        var scroll = new ScrollViewer { Content = details };
        Grid.SetColumn(scroll, 1);
        grid.Children.Add(scroll);

        Content = grid;
    }

    private Button ServerButton(string text, string? address)
    {
        var button = new Button
        {
            Content = new TextBlock { Text = text, TextTrimming = TextTrimming.CharacterEllipsis },
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsEnabled = _vm!.Address != address
        };
        button.Click += (_, _) =>
        {
            _vm.Address = address;
            Rebuild();
        };
        return button;
    }

    private static void Build(StackPanel panel, PlayStats.Data data, string? address)
    {
        var sessions = data.Sessions.Where(s => address == null || s.Address == address).ToList();

        void Header(string text) => panel.Children.Add(new TextBlock
            { Text = text.ToUpperInvariant(), Foreground = Accent, FontSize = 16, FontWeight = FontWeight.Bold });
        void Text(string text, double opacity = 1) => panel.Children.Add(new TextBlock
            { Text = text, Opacity = opacity, TextWrapping = TextWrapping.Wrap });

        Header(address == null ? L("stats-overview") : ServerName(address));
        if (address != null)
            Text(address, 0.6);
        if (data.Edited)
            Text(L("stats-edited"));
        Text(L("stats-about"), 0.6);

        var cards = new WrapPanel();
        void Card(string label, string value)
        {
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock { Text = value, Foreground = Info, FontSize = 22 });
            stack.Children.Add(new TextBlock { Text = label, FontSize = 11, Opacity = 0.7 });
            cards.Children.Add(new Border
            {
                Background = Panel, BorderBrush = Accent, BorderThickness = new Thickness(3, 0, 0, 0),
                Padding = new Thickness(12, 6), Margin = new Thickness(0, 0, 8, 8), MinWidth = 130, Child = stack
            });
        }

        Card(L("stats-card-visits"), sessions.Count.ToString());
        Card(L("stats-card-hours"), Duration(sessions.Sum(s => s.Seconds)));
        Card(L("stats-card-average"), Duration(sessions.Count == 0 ? 0 : sessions.Average(s => s.Seconds)));
        Card(L("stats-card-longest"), Duration(sessions.Count == 0 ? 0 : sessions.Max(s => s.Seconds)));
        Card(L("stats-card-first"), sessions.Count == 0 ? "—" : sessions.Min(s => s.Start).ToLocalTime().ToString("d"));
        Card(L("stats-card-last"), sessions.Count == 0 ? "—" : sessions.Max(s => s.Start).ToLocalTime().ToString("g"));
        panel.Children.Add(cards);

        void Chart(string title, IReadOnlyList<double> values, string from, string to, Func<double, string> format)
        {
            Header(title);
            Text(L("stats-peak") + " " + format(values.Max()), 0.7);
            panel.Children.Add(new BarChart(values, format));
            var axis = new DockPanel();
            var left = new TextBlock { Text = from, FontSize = 11, Opacity = 0.6 };
            DockPanel.SetDock(left, Dock.Left);
            axis.Children.Add(left);
            axis.Children.Add(new TextBlock
                { Text = to, FontSize = 11, Opacity = 0.6, HorizontalAlignment = HorizontalAlignment.Right });
            panel.Children.Add(axis);
        }

        var today = DateTime.Now.Date;
        Chart(L("stats-chart-days"), Enumerable.Range(0, 14)
                .Select(i => today.AddDays(i - 13))
                .Select(day => sessions.Where(s => s.Start.ToLocalTime().Date == day).Sum(s => s.Seconds) / 3600)
                .ToList(),
            today.AddDays(-13).ToString("d"), today.ToString("d"), hours => Duration(hours * 3600));

        if (address == null)
        {
            Header(L("stats-past"));
            Text(L("stats-past-about"), 0.6);
            foreach (var (fork, used) in PastBuilds())
                Text($"{fork}: {used}");
            return;
        }

        var samples = data.Online.GetValueOrDefault(address) ?? new List<PlayStats.Sample>();
        Chart(L("stats-chart-online"), Enumerable.Range(0, 24)
                .Select(i => DateTime.UtcNow.AddHours(i - 23))
                .Select(hour => samples.Where(s => s.Time <= hour && s.Time > hour.AddHours(-1))
                    .Select(s => (double) s.Players).DefaultIfEmpty(0).Average())
                .ToList(),
            DateTime.Now.AddHours(-23).ToString("t"), DateTime.Now.ToString("t"), players => players.ToString("F0"));

        Header(L("stats-note"));
        var note = new TextBox { AcceptsReturn = true, Height = 80, Text = data.Notes.GetValueOrDefault(address) };
        note.LostFocus += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(note.Text))
                data.Notes.Remove(address);
            else
                data.Notes[address] = note.Text;
            PlayStats.Save();
        };
        panel.Children.Add(note);
    }

    // The only history from before statistics existed: when each downloaded game build was last used.
    private static IEnumerable<(string Fork, string Used)> PastBuilds()
    {
        try
        {
            using var con = ContentManager.GetSqliteConnection();
            return con.Query<(string, string)>(
                "SELECT ForkId, MAX(LastUsed) FROM ContentVersion GROUP BY ForkId ORDER BY 2 DESC").ToArray();
        }
        catch (Exception e)
        {
            Log.Warning(e, "Could not read past builds");
            return Array.Empty<(string, string)>();
        }
    }
}
