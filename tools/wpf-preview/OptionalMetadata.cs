using System.Windows;
using System.Windows.Controls;

namespace Yaac.WpfPreview;

/// Displays complete metadata items in priority order. A narrow dock drops the target before
/// the model. The row tooltip still contains the full metadata.
public sealed class OptionalMetadata : Panel
{
    public static readonly DependencyProperty TrimFirstProperty = DependencyProperty.Register(nameof(TrimFirst),
        typeof(bool), typeof(OptionalMetadata), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsArrange));
    public bool TrimFirst { get => (bool)GetValue(TrimFirstProperty); set => SetValue(TrimFirstProperty, value); }

    protected override Size MeasureOverride(Size available)
    {
        double width = 0, height = 0;
        foreach (UIElement child in InternalChildren)
        {
            child.Measure(new Size(double.PositiveInfinity, available.Height));
            width += child.DesiredSize.Width;
            height = Math.Max(height, child.DesiredSize.Height);
        }
        return new Size(Math.Min(width, available.Width), height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        double x = 0;
        bool fits = true;
        foreach (UIElement child in InternalChildren)
        {
            double width = child == InternalChildren[0] && TrimFirst
                ? Math.Min(child.DesiredSize.Width, finalSize.Width) : child.DesiredSize.Width;
            fits &= x + width <= finalSize.Width;
            // Collapsed layout slots keep secondary items out of both hit testing and the print.
            child.Arrange(fits ? new Rect(x, 0, width, finalSize.Height) : new Rect(finalSize.Width, 0, 0, 0));
            x += width;
        }
        return finalSize;
    }
}
