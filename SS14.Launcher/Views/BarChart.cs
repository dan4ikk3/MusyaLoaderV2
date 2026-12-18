using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace SS14.Launcher.Views;

public sealed class BarChart : Control
{
    private static readonly IBrush Bar = new SolidColorBrush(Color.Parse("#5EF6FF"));
    private readonly IReadOnlyList<double> _values;
    private readonly Func<double, string> _format;

    public BarChart(IReadOnlyList<double> values, Func<double, string> format)
    {
        _values = values;
        _format = format;
        Height = 110;
    }

    public override void Render(DrawingContext context)
    {
        if (_values.Count == 0)
            return;

        const double labelRoom = 14;
        var max = Math.Max(_values.Max(), 0.0001);
        var step = Bounds.Width / _values.Count;
        for (var i = 0; i < _values.Count; i++)
        {
            var height = _values[i] / max * (Bounds.Height - labelRoom - 2);
            var top = Bounds.Height - 1 - height;
            context.FillRectangle(Bar, new Rect(i * step + 1, top, Math.Max(1, step - 3), height));

            if (_values[i] <= 0)
                continue;

            // The exact value above each bar.
            var text = new FormattedText(_format(_values[i]), CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight, Typeface.Default, 10, Brushes.White);
            context.DrawText(text, new Point(i * step + Math.Max(0, (step - text.Width) / 2), top - 13));
        }

        context.FillRectangle(Brushes.Gray, new Rect(0, Bounds.Height - 1, Bounds.Width, 1));
    }
}
