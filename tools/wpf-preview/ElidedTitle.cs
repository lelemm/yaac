using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace Yaac.WpfPreview;

/// Shapes the ellipsis with the prefix so a space before the ellipsis keeps its advance.
public sealed class ElidedTitle : Decorator
{
    public static readonly DependencyProperty FullTextProperty = DependencyProperty.Register(
        nameof(FullText), typeof(string), typeof(ElidedTitle),
        new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsMeasure,
            (d, e) => AutomationProperties.SetName(((ElidedTitle)d).label, e.NewValue as string ?? "")));

    public string FullText { get => (string)GetValue(FullTextProperty); set => SetValue(FullTextProperty, value); }

    private readonly TextBlock label = new() { Name = "Title", VerticalAlignment = VerticalAlignment.Center };

    public ElidedTitle() => Child = label;

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        InvalidateMeasure();
    }

    protected override Size MeasureOverride(Size constraint)
    {
        var full = Shape(FullText ?? "");
        return new Size(Math.Min(constraint.Width, full.WidthIncludingTrailingWhitespace),
            Math.Min(constraint.Height, full.Height));
    }

    protected override Size ArrangeOverride(Size size)
    {
        string fullText = FullText ?? "";
        string displayed = fullText;
        if (Advance(fullText) > size.Width)
        {
            displayed = "";
            var starts = StringInfo.ParseCombiningCharacters(fullText);
            int first = 0;
            int last = starts.Length - 1;
            while (first <= last)
            {
                int middle = first + (last - first) / 2;
                string candidate = fullText[..starts[middle]] + "…";
                if (Advance(candidate) <= size.Width)
                {
                    displayed = candidate;
                    first = middle + 1;
                }
                else
                    last = middle - 1;
            }
        }
        if (label.Text != displayed)
            label.Text = displayed;
        label.Measure(size);
        label.Arrange(new Rect(size));
        return size;
    }

    private double Advance(string text) => Shape(text).WidthIncludingTrailingWhitespace;

    private FormattedText Shape(string text) => new(text, label.Language.GetSpecificCulture(),
        label.FlowDirection, new Typeface(label.FontFamily, label.FontStyle, label.FontWeight, label.FontStretch),
        label.FontSize, label.Foreground, null, TextOptions.GetTextFormattingMode(label),
        VisualTreeHelper.GetDpi(label).PixelsPerDip);
}
