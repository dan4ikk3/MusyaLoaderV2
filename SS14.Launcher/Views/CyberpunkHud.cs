using System;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Serilog;
using SS14.Launcher.Utility;

namespace SS14.Launcher.Views;

/// <summary>
/// Decorative layer of the Cyberpunk theme: neon city, sun, grid, scanlines and HUD corners.
/// Drawn only when the size changes, there is no animation.
/// </summary>
public sealed class CyberpunkHud : Control
{
    public static readonly StyledProperty<IBrush> PrimaryProperty =
        AvaloniaProperty.Register<CyberpunkHud, IBrush>(nameof(Primary), Brushes.Cyan);

    public static readonly StyledProperty<IBrush> SecondaryProperty =
        AvaloniaProperty.Register<CyberpunkHud, IBrush>(nameof(Secondary), Brushes.Magenta);

    public IBrush Primary
    {
        get => GetValue(PrimaryProperty);
        set => SetValue(PrimaryProperty, value);
    }

    public IBrush Secondary
    {
        get => GetValue(SecondaryProperty);
        set => SetValue(SecondaryProperty, value);
    }

    static CyberpunkHud() => AffectsRender<CyberpunkHud>(PrimaryProperty, SecondaryProperty);

    private static readonly IBrush Yellow = new SolidColorBrush(Color.Parse("#FCEE0A"));
    private static readonly IBrush Building = new SolidColorBrush(Color.Parse("#2C2450"));
    private static readonly IBrush Scanline = new SolidColorBrush(Color.Parse("#12000000"));

    // The user's own art (a character, a mascot), shown in the bottom right corner.
    private static Bitmap? _art;
    private static bool _artLoaded;
    private static event Action? ArtChanged;

    private static string ArtPath => Path.Combine(LauncherPaths.DirUserData, "cyberpunk.png");

    /// <summary>Copies the picked PNG into the data folder, null removes it.</summary>
    public static void SetArt(string? source)
    {
        try
        {
            if (source == null)
            {
                File.Delete(ArtPath);
            }
            else
            {
                // Make sure it decodes before replacing the current one.
                using (new Bitmap(source)) { }
                if (!string.Equals(Path.GetFullPath(source), Path.GetFullPath(ArtPath), StringComparison.Ordinal))
                    File.Copy(source, ArtPath, true);
            }
        }
        catch (Exception e)
        {
            Log.Warning(e, "Could not change the theme picture");
            return;
        }

        var old = _art;
        _art = LoadArt();
        _artLoaded = true;
        ArtChanged?.Invoke();
        old?.Dispose();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ArtChanged += InvalidateVisual;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        ArtChanged -= InvalidateVisual;
    }

    public CyberpunkHud()
    {
        IsHitTestVisible = false;
        ClipToBounds = true;
    }

    public override void Render(DrawingContext context)
    {
        var w = Bounds.Width;
        var h = Bounds.Height;
        if (w <= 0 || h <= 0)
            return;

        using (context.PushOpacity(0.22))
        {
            DrawSun(context, new Point(w * 0.78, h - 70), 55);
            DrawCity(context, w, h);
            DrawGrid(context, w, h);
        }

        if (!_artLoaded)
        {
            _art = LoadArt();
            _artLoaded = true;
        }

        if (_art is { } art)
        {
            var height = Math.Min(h * 0.6, art.Size.Height);
            var width = art.Size.Width * height / art.Size.Height;
            using (context.PushOpacity(0.35))
                context.DrawImage(art, new Rect(w - width, h - height, width, height));
        }

        for (double y = 0; y < h; y += 4)
            context.FillRectangle(Scanline, new Rect(0, y, w, 1));

        using (context.PushOpacity(0.8))
            DrawCorners(context, w, h);
    }

    private void DrawSun(DrawingContext context, Point center, double radius)
    {
        // Horizontal slices with widening gaps.
        for (double y = -radius; y < radius; y += 7)
        {
            var half = Math.Sqrt(radius * radius - y * y);
            var thickness = Math.Max(2, 5 - (y + radius) / 30);
            context.FillRectangle(Secondary, new Rect(center.X - half, center.Y + y, half * 2, thickness));
        }
    }

    private void DrawCity(DrawingContext context, double w, double h)
    {
        // Fixed seed: the skyline stays the same after a redraw.
        var random = new Random(2077);
        for (double x = 0; x < w;)
        {
            var width = random.Next(28, 64);
            var height = random.Next(30, 110);
            var top = h - 30 - height;
            context.FillRectangle(Building, new Rect(x, top, width, height));
            context.FillRectangle(Primary, new Rect(x, top, width, 1));

            for (var wy = top + 8; wy < h - 38; wy += 9)
            for (var wx = x + 5; wx < x + width - 6; wx += 9)
            {
                if (random.Next(5) == 0)
                    context.FillRectangle(random.Next(3) == 0 ? Yellow : Primary, new Rect(wx, wy, 3, 3));
            }

            x += width + 3;
        }
    }

    private void DrawGrid(DrawingContext context, double w, double h)
    {
        var pen = new Pen(Secondary, 1);
        var horizon = h - 30;
        for (var i = -12; i <= 12; i++)
            context.DrawLine(pen, new Point(w / 2 + i * 26, horizon), new Point(w / 2 + i * 110, h));

        for (double offset = 0; offset < 30; offset = offset * 1.6 + 3)
            context.DrawLine(pen, new Point(0, horizon + offset), new Point(w, horizon + offset));
    }

    private void DrawCorners(DrawingContext context, double w, double h)
    {
        var cyan = new Pen(Primary, 2);
        var magenta = new Pen(Secondary, 2);

        context.DrawLine(cyan, new Point(2, 40), new Point(2, 12));
        context.DrawLine(cyan, new Point(2, 12), new Point(12, 2));
        context.DrawLine(cyan, new Point(12, 2), new Point(90, 2));

        context.DrawLine(magenta, new Point(w - 2, h - 40), new Point(w - 2, h - 12));
        context.DrawLine(magenta, new Point(w - 2, h - 12), new Point(w - 12, h - 2));
        context.DrawLine(magenta, new Point(w - 12, h - 2), new Point(w - 90, h - 2));

        context.FillRectangle(Yellow, new Rect(96, 1, 18, 3));
        context.FillRectangle(Yellow, new Rect(w - 114, h - 4, 18, 3));
    }

    private static Bitmap? LoadArt()
    {
        var path = ArtPath;
        if (!File.Exists(path))
            return null;

        try
        {
            return new Bitmap(path);
        }
        catch (Exception e)
        {
            Log.Warning(e, "Could not load {Path}", path);
            return null;
        }
    }
}
