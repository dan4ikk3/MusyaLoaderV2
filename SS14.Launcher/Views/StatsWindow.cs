using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using SS14.Launcher.Localization;
using SS14.Launcher.Models;

namespace SS14.Launcher.Views;

/// <summary>
/// Personal statistics: for one server, or for everything when the address is null.
/// </summary>
public sealed class StatsWindow : Window
{
    public StatsWindow(string? address, string title)
    {
        var loc = LocalizationManager.Instance;
        var data = PlayStats.Current;
        var sessions = data.Sessions.Where(s => address == null || s.Address == address).ToList();

        Title = title;
        Width = 520;
        Height = 560;

        var panel = new StackPanel { Margin = new Thickness(16), Spacing = 8 };
        void Text(string text) => panel.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap });

        Text(title);
        if (data.Edited)
            Text(loc.GetString("stats-edited"));
        Text(loc.GetString("stats-visits", ("count", sessions.Count)));
        Text(loc.GetString("stats-hours", ("hours", (sessions.Sum(s => s.Seconds) / 3600).ToString("F1"))));
        if (sessions.Count > 0)
            Text(loc.GetString("stats-last", ("date", sessions.Max(s => s.Start).ToLocalTime().ToString("g"))));

        var today = DateTime.Now.Date;
        var perDay = Enumerable.Range(0, 14)
            .Select(i => today.AddDays(i - 13))
            .Select(day => sessions.Where(s => s.Start.ToLocalTime().Date == day).Sum(s => s.Seconds) / 3600)
            .ToList();
        Text(loc.GetString("stats-per-day", ("max", perDay.Max().ToString("F1"))));
        panel.Children.Add(new BarChart(perDay));

        if (address == null)
        {
            Text(loc.GetString("stats-top"));
            foreach (var server in sessions.GroupBy(s => s.Address)
                         .OrderByDescending(g => g.Sum(s => s.Seconds)).Take(10))
            {
                Text($"{server.Key}: {server.Sum(s => s.Seconds) / 3600:F1}");
            }
        }
        else
        {
            var samples = data.Online.TryGetValue(address, out var list)
                ? list.Where(s => s.Time > DateTime.UtcNow.AddDays(-1)).ToList()
                : new();
            var hourly = Enumerable.Range(0, 24)
                .Select(i => DateTime.UtcNow.AddHours(i - 23))
                .Select(hour => samples.Where(s => s.Time <= hour && s.Time > hour.AddHours(-1))
                    .Select(s => (double) s.Players).DefaultIfEmpty(0).Average())
                .ToList();
            Text(loc.GetString("stats-online", ("max", hourly.Max().ToString("F0"))));
            panel.Children.Add(new BarChart(hourly));

            Text(loc.GetString("stats-note"));
            var note = new TextBox
            {
                AcceptsReturn = true,
                Height = 80,
                Text = data.Notes.GetValueOrDefault(address)
            };
            panel.Children.Add(note);
            Closing += (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(note.Text))
                    data.Notes.Remove(address);
                else
                    data.Notes[address] = note.Text;
                PlayStats.Save();
            };
        }

        Content = new ScrollViewer { Content = panel };
    }
}
