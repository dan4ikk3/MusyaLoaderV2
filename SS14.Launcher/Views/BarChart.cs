using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace SS14.Launcher.Views;

public sealed class BarChart : Control
{
    private static readonly IBrush Bar = new SolidColorBrush(Color.Parse("#5EF6FF"));
    private readonly IReadOnlyList<double> _values;

    public BarChart(IReadOnlyList<double> values)
    {
        _values = values;
        Height = 90;
    }

    public override void Render(DrawingContext context)
    {
        if (_values.Count == 0)
            return;

        var max = Math.Max(_values.Max(), 0.0001);
        var step = Bounds.Width / _values.Count;
        for (var i = 0; i < _values.Count; i++)
        {
            var height = _values[i] / max * (Bounds.Height - 2);
            context.FillRectangle(Bar,
                new Rect(i * step, Bounds.Height - height, Math.Max(1, step - 2), height));
        }

        context.FillRectangle(Brushes.Gray, new Rect(0, Bounds.Height - 1, Bounds.Width, 1));
    }
}
