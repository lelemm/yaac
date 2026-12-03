using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Yaac.WpfPreview.Views;

internal sealed class ApprovalCommand : Border
{
    private readonly TranscriptRowState state;
    private readonly string key;
    private readonly TranscriptText text;
    private readonly CommandPreview preview;

    public ApprovalCommand(TranscriptRowState state, string key, TranscriptText text)
    {
        this.state = state;
        this.key = key;
        this.text = text;
        SetResourceReference(BackgroundProperty, "YaacInput");
        SetResourceReference(CornerRadiusProperty, "Design.radius.control.corners");
        var x = InteractionSurface.Metric("space.m");
        var y = InteractionSurface.Metric("space.s");
        Padding = new Thickness(x, y, x, y);
        text.Foreground = TranscriptColors.Text;
        text.SetTypography("mono");

        var copy = TranscriptText.CopyButton(() => Command, "Copy command");
        copy.Foreground = TranscriptColors.Muted;
        var disclosure = TranscriptText.SmallButton("Show full command");
        disclosure.Foreground = TranscriptColors.Muted;
        preview = new CommandPreview(text, copy, disclosure, () => state.Expanded.GetValueOrDefault(key));
        preview.Children.Add(text);
        preview.Children.Add(copy);
        preview.Children.Add(disclosure);
        disclosure.Click += (_, _) =>
        {
            state.Expanded[key] = !state.Expanded.GetValueOrDefault(key);
            preview.InvalidateMeasure();
        };
        Child = preview;
    }

    private string Command { get; set; } = "";

    public void Show(string value)
    {
        Command = value;
        text.Show(value, "commandPreview");
    }

    private sealed class CommandPreview(TranscriptText text, Button copy, Button disclosure, Func<bool> expanded)
        : Panel
    {
        private double textHeight;

        protected override Size MeasureOverride(Size available)
        {
            copy.Measure(available);
            var copyReserve = copy.DesiredSize.Width + InteractionSurface.Metric("space.s");
            var textWidth = Math.Max(0, available.Width - copyReserve);
            text.Measure(new Size(textWidth, double.PositiveInfinity));
            var open = expanded();
            var lineHeight = InteractionSurface.Metric("type.mono.line");
            var lines = (int)Math.Round(text.DesiredSize.Height / lineHeight);
            textHeight = open ? text.DesiredSize.Height : Math.Min(3 * lineHeight, text.DesiredSize.Height);
            disclosure.Visibility = lines > 3 ? Visibility.Visible : Visibility.Collapsed;
            disclosure.Content = open ? "Show fewer lines" : $"Show all {lines} lines";
            disclosure.Measure(new Size(textWidth, available.Height));
            return new Size(Math.Max(text.DesiredSize.Width, disclosure.DesiredSize.Width) + copyReserve,
                Math.Max(lineHeight, textHeight) + disclosure.DesiredSize.Height);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var lineHeight = InteractionSurface.Metric("type.mono.line");
            var copyWidth = copy.DesiredSize.Width;
            var copyHeight = copy.DesiredSize.Height;
            var textWidth = Math.Max(0, finalSize.Width - copyWidth - InteractionSurface.Metric("space.s"));
            text.Arrange(new Rect(0, 0, textWidth, text.DesiredSize.Height));
            text.Clip = text.DesiredSize.Height > textHeight
                ? new RectangleGeometry(new Rect(0, 0, textWidth, textHeight))
                : null;
            // Center the small button on the first line, using two DIP of the plate's padding.
            copy.Arrange(new Rect(finalSize.Width - copyWidth, (lineHeight - copyHeight) / 2, copyWidth, copyHeight));
            var disclosureSize = disclosure.DesiredSize;
            disclosure.Arrange(new Rect(new Point(textWidth - disclosureSize.Width, Math.Max(lineHeight, textHeight)),
                disclosureSize));
            return finalSize;
        }
    }
}
