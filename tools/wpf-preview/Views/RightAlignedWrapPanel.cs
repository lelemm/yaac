using System.Windows;
using System.Windows.Controls;

namespace Yaac.WpfPreview.Views;

/// <summary>Fills each row from the right while keeping each child's own text direction.</summary>
public sealed class RightAlignedWrapPanel : Panel
{
    public static readonly DependencyProperty GapProperty = DependencyProperty.Register(
        nameof(Gap), typeof(double), typeof(RightAlignedWrapPanel),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public double Gap
    {
        get => (double)GetValue(GapProperty);
        set => SetValue(GapProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (UIElement child in InternalChildren)
            child.Measure(availableSize);
        return LayoutRows(availableSize.Width, arrange: false);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        LayoutRows(finalSize.Width, arrange: true);
        return finalSize;
    }

    private Size LayoutRows(double width, bool arrange)
    {
        double widest = 0, top = 0, rowWidth = 0, rowHeight = 0;
        var row = new List<(UIElement Child, double Right)>();
        foreach (UIElement child in InternalChildren)
        {
            if (child.Visibility == Visibility.Collapsed)
                continue;
            var size = child.DesiredSize;
            double offset = row.Count == 0 ? 0 : rowWidth + Gap;
            if (row.Count != 0 && offset + size.Width > width)
            {
                FinishRow();
                offset = 0;
            }
            rowWidth = offset + size.Width;
            rowHeight = Math.Max(rowHeight, size.Height);
            row.Add((child, rowWidth));
        }
        FinishRow();
        return new Size(widest, top);

        void FinishRow()
        {
            if (arrange)
                foreach (var (child, right) in row)
                {
                    var size = child.DesiredSize;
                    child.Arrange(new Rect(width - right, top + (rowHeight - size.Height) / 2, size.Width, size.Height));
                }
            widest = Math.Max(widest, rowWidth);
            top += rowHeight;
            row.Clear();
            rowWidth = rowHeight = 0;
        }
    }
}
