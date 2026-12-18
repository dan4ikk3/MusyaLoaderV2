using System;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Serilog;
using Splat;
using SS14.Launcher.Models.Data;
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

    public static readonly StyledProperty<bool> ShardsProperty =
        AvaloniaProperty.Register<CyberpunkHud, bool>(nameof(Shards));

    public bool Shards
    {
        get => GetValue(ShardsProperty);
        set => SetValue(ShardsProperty, value);
    }

    static CyberpunkHud() => AffectsRender<CyberpunkHud>(PrimaryProperty, SecondaryProperty, ShardsProperty);

    private static readonly IBrush Yellow = new SolidColorBrush(Color.Parse("#FCEE0A"));

    // The user's own art (a character, a mascot), shown in the bottom right corner.
    private static Bitmap? _art;
    private static bool _artLoaded;
    private static event Action? ArtChanged;

    private static string ArtPath => Path.Combine(LauncherPaths.DirUserData, "cyberpunk.png");

    /// <summary>Copies the picked PNG into the data folder, null removes it.</summary>
    public static void Refresh() => ArtChanged?.Invoke();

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

        using (context.PushOpacity(Shards ? 0.6 : 0.35))
        {
            if (Shards)
                DrawShards(context, w, h);
            else
                DrawGauges(context, w, h);
        }

        if (!_artLoaded)
        {
            _art = LoadArt();
            _artLoaded = true;
        }

        if (_art is { } art)
        {
            var height = Math.Min(h * 0.75, art.Size.Height);
            var width = art.Size.Width * height / art.Size.Height;
            var percent = Locator.Current.GetService<DataManager>()?.GetCVar(CVars.ArtOpacity) ?? 85;
            using (context.PushOpacity(Math.Clamp(percent, 10, 100) / 100.0))
                context.DrawImage(art, new Rect(w - width, h - height, width, height));
        }

        using (context.PushOpacity(0.8))
            DrawCorners(context, w, h);
    }

    // Segmented side bars, like an implant screen.
    private void DrawGauges(DrawingContext context, double w, double h)
    {
        for (var i = 0; i < 28; i++)
        {
            var y = h - 40 - i * 7;
            var lit = i < 11;
            context.FillRectangle(lit ? Yellow : Secondary, new Rect(6, y, lit ? 14 : 8, 3));
            context.FillRectangle(lit ? Primary : Secondary, new Rect(w - (lit ? 20 : 14), y, lit ? 14 : 8, 3));
        }
    }

    // Jagged red blades with white paint speckles from the top left corner.
    private void DrawShards(DrawingContext context, double w, double h)
    {
        void Polygon(IBrush brush, params Point[] points) =>
            context.DrawGeometry(brush, null, new PolylineGeometry(points, true) );

        Polygon(Secondary, new(0, 0), new(260, 0), new(150, 26), new(210, 38), new(96, 56),
            new(132, 92), new(48, 82), new(62, 170), new(22, 116), new(0, 210));
        Polygon(Yellow, new(w, h), new(w - 190, h), new(w - 70, h - 22), new(w - 120, h - 52), new(w, h - 120));
        Polygon(Primary, new(w, h - 30), new(w - 90, h - 8), new(w - 30, h - 44), new(w, h - 190));

        Polygon(Yellow, new(w - 250, 0), new(w - 150, 0), new(w - 190, 22), new(w - 280, 22));
        Polygon(Secondary, new(w - 120, 0), new(w - 40, 0), new(w - 80, 46), new(w - 150, 30));

        var random = new Random(7);
        for (var i = 0; i < 70; i++)
        {
            var x = random.NextDouble() * 130;
            var y = random.NextDouble() * 70 * (1 - x / 180);
            var size = random.Next(1, 4);
            context.FillRectangle(Brushes.White, new Rect(x, y, size, size));
        }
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
