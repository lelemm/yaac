using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Yaac.WpfPreview;

/// A static mark drawn from the same dimensions as the desktop design table.
public sealed class DashedCircleGlyph : Control
{
    public DashedCircleGlyph()
    {
        Focusable = false;
        IsHitTestVisible = false;
    }

    protected override void OnRender(DrawingContext drawing)
    {
        double size = Math.Min(ActualWidth, ActualHeight);
        if (size <= 0) return;

        double radius = size * Metric("radius");
        double stroke = Math.Max(Metric("strokeMin"), size * Metric("stroke"));
        int count = (int)Metric("dashes");
        double step = Math.Tau / count;
        double sweep = step * Metric("dash");
        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        var pen = new Pen(Foreground, stroke);
        var shape = new StreamGeometry();
        using (var path = shape.Open())
        {
            for (int i = 0; i < count; i++)
            {
                double angle = i * step;
                path.BeginFigure(Position(angle), isFilled: false, isClosed: false);
                path.ArcTo(Position(angle + sweep), new Size(radius, radius), 0,
                    isLargeArc: false, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
            }
        }
        drawing.DrawGeometry(null, pen, shape);

        Point Position(double angle) => center + new Vector(Math.Cos(angle) * radius, Math.Sin(angle) * radius);
    }

    private static double Metric(string name) => InteractionSurface.Metric("drawn.dashedCircle." + name);
}
