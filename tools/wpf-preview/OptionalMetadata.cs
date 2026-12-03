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

    // Higher priority values disappear first. Required items have priority zero.
    public static readonly DependencyProperty DropPriorityProperty = DependencyProperty.RegisterAttached("DropPriority",
        typeof(int), typeof(OptionalMetadata), new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsParentArrange));
    public static void SetDropPriority(DependencyObject item, int value) => item.SetValue(DropPriorityProperty, value);
    public static int GetDropPriority(DependencyObject item) => (int)item.GetValue(DropPriorityProperty);
    public int TrimIndex { get; set; } = -1;
    public double Gap { get; set; }

    private double[] measuredWidths = [];

    protected override Size MeasureOverride(Size available)
    {
        double width = 0, height = 0;
        measuredWidths = new double[InternalChildren.Count];
        for (int i = 0; i < InternalChildren.Count; i++)
        {
            var child = InternalChildren[i];
            child.Measure(new Size(double.PositiveInfinity, available.Height));
            measuredWidths[i] = child.DesiredSize.Width;
            if (child.DesiredSize.Width > 0) width += (width > 0 ? Gap : 0) + child.DesiredSize.Width;
            height = Math.Max(height, child.DesiredSize.Height);
        }
        var fitted = Fit(available.Width);
        int trim = TrimFirst ? 0 : TrimIndex;
        if (trim >= 0 && trim < fitted.Length && fitted[trim] < measuredWidths[trim])
            InternalChildren[trim].Measure(new Size(fitted[trim], available.Height));
        return new Size(Math.Min(width, available.Width), height);
    }

    private double[] Fit(double available)
    {
        var widths = (double[])measuredWidths.Clone();
        double total = widths.Sum() + Math.Max(0, widths.Count(w => w > 0) - 1) * Gap;
        foreach (int i in Enumerable.Range(0, widths.Length).Where(i => widths[i] > 0 && GetDropPriority(InternalChildren[i]) > 0)
                     .OrderByDescending(i => GetDropPriority(InternalChildren[i])))
        {
            if (total <= available) break;
            total -= widths[i] + Gap;
            widths[i] = 0;
        }
        int trim = TrimFirst ? 0 : TrimIndex;
        if (total > available && trim >= 0 && trim < widths.Length)
            widths[trim] = Math.Max(0, widths[trim] - (total - available));
        return widths;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var widths = Fit(finalSize.Width);
        double x = 0;
        for (int i = 0; i < widths.Length; i++)
        {
            if (widths[i] == 0)
            {
                InternalChildren[i].Arrange(new Rect(finalSize.Width, 0, 0, 0));
                continue;
            }
            if (x > 0) x += Gap;
            InternalChildren[i].Arrange(new Rect(x, 0, widths[i], finalSize.Height));
            x += widths[i];
        }
        return finalSize;
    }
}
