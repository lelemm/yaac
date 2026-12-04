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
            if (child is not TextBlock)
                child.Measure(availableSize);
        return LayoutRows(availableSize.Width, availableSize.Height, arrange: false);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        LayoutRows(finalSize.Width, finalSize.Height, arrange: true);
        return finalSize;
    }

    private Size LayoutRows(double width, double height, bool arrange)
    {
        double widest = 0, top = 0, rowWidth = 0, rowHeight = 0;
        var row = new List<(UIElement Child, double Right)>();
        TextBlock? hint = null;
        foreach (UIElement child in InternalChildren)
        {
            if (child.Visibility == Visibility.Collapsed)
                continue;
            if (child is TextBlock label)
            {
                hint = label;
                continue;
            }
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
        // The inline hint uses the space to the left of the last row's actions.
        if (hint is not null)
        {
            double gap = row.Count == 0 ? 0 : Gap;
            double room = Math.Max(0, width - rowWidth - gap);
            if (!arrange)
                hint.Measure(new Size(room, height));
            var hintSize = hint.DesiredSize;
            rowHeight = Math.Max(rowHeight, hintSize.Height);
            if (arrange)
                hint.Arrange(new Rect(0, top + (rowHeight - hintSize.Height) / 2, room, hintSize.Height));
            widest = Math.Max(widest, rowWidth + gap + hintSize.Width);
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
