using System.Windows;
using System.Windows.Controls;

namespace Yaac.WpfPreview.Views;

/// Arranges the name, default label, image mark and right-aligned effort range in a model row.
internal sealed class ComposerModelFace : Panel
{
    private readonly double[] naturalWidths = new double[4];

    protected override Size MeasureOverride(Size available)
    {
        var height = 0d;
        for (var index = 0; index < InternalChildren.Count; index++)
        {
            var child = InternalChildren[index];
            child.Measure(new Size(double.PositiveInfinity, available.Height));
            naturalWidths[index] = child.DesiredSize.Width;
            height = Math.Max(height, child.DesiredSize.Height);
        }

        var widths = Fit(available.Width);
        if (widths[0] < naturalWidths[0])
            InternalChildren[0].Measure(new Size(widths[0], available.Height));
        return new Size(Total(widths), height);
    }

    protected override Size ArrangeOverride(Size available)
    {
        var widths = Fit(available.Width);
        var gap = InteractionSurface.Metric("space.s");
        var x = 0d;
        for (var index = 0; index < widths.Length; index++)
        {
            var child = InternalChildren[index];
            var width = widths[index];
            var left = width == 0 || index == widths.Length - 1 ? available.Width - width : x;
            child.Arrange(new Rect(left, 0, width, available.Height));
            if (width > 0)
                x += width + gap;
        }
        return available;
    }

    // Give up the effort range, then the image mark, then the default label. The
    // full metadata remains in the row's tooltip and accessible description.
    private double[] Fit(double available)
    {
        var widths = (double[])naturalWidths.Clone();
        for (var index = widths.Length - 1; index > 0 && Total(widths) > available; index--)
            widths[index] = 0;
        widths[0] = Math.Max(0, Math.Min(widths[0], available));
        return widths;
    }

    private static double Total(double[] widths) =>
        widths.Sum() + Math.Max(0, widths.Count(width => width > 0) - 1) * InteractionSurface.Metric("space.s");
}
