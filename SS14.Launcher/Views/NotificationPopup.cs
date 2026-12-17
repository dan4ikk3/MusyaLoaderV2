using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace SS14.Launcher.Views;

/// <summary>
/// Small topmost window in the screen corner. Visible with a minimized launcher and does not take focus.
/// </summary>
public static class NotificationPopup
{
    private static int _open;

    public static void Show(string title, string message, Action? onClick = null)
    {
        var panel = new StackPanel { Margin = new Thickness(12), Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
        panel.Children.Add(new TextBlock { Text = title, FontWeight = FontWeight.Bold, TextTrimming = TextTrimming.CharacterEllipsis });
        panel.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap });

        var window = new Window
        {
            Width = 320,
            Height = 80,
            CanResize = false,
            ShowActivated = false,
            ShowInTaskbar = false,
            Topmost = true,
            SystemDecorations = SystemDecorations.BorderOnly,
            Content = panel
        };
        window.PointerPressed += (_, _) =>
        {
            onClick?.Invoke();
            window.Close();
        };
        window.Closed += (_, _) => _open--;

        if (window.Screens.Primary is { } screen)
        {
            var width = (int)(320 * screen.Scaling);
            var height = (int)(90 * screen.Scaling);
            window.Position = new PixelPoint(
                screen.WorkingArea.Right - width - 12,
                screen.WorkingArea.Bottom - height * (_open + 1));
        }

        _open++;
        window.Show();
        DispatcherTimer.RunOnce(window.Close, TimeSpan.FromSeconds(8));
    }
}
