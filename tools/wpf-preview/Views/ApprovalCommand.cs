using System.Windows;
using System.Windows.Automation;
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

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        var disclosure = TranscriptText.SmallButton("Show full command");
        actions.Children.Add(disclosure);
        actions.Children.Add(TranscriptText.CopyButton(() => Command, "Copy command"));
        preview = new CommandPreview(text, actions, disclosure, () => state.Expanded.GetValueOrDefault(key));
        preview.Children.Add(text);
        preview.Children.Add(actions);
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

    private sealed class CommandPreview(TranscriptText text, StackPanel actions, Button disclosure, Func<bool> expanded)
        : Panel
    {
        private double textHeight;

        protected override Size MeasureOverride(Size available)
        {
            text.Measure(new Size(available.Width, double.PositiveInfinity));
            var open = expanded();
            var lineHeight = InteractionSurface.Metric("type.mono.line");
            var lines = (int)Math.Round(text.DesiredSize.Height / lineHeight);
            textHeight = open ? text.DesiredSize.Height : Math.Min(3 * lineHeight, text.DesiredSize.Height);
            disclosure.Visibility = lines > 3 ? Visibility.Visible : Visibility.Collapsed;
            disclosure.Content = open ? "Hide command" : $"Show all {lines} lines";
            actions.Measure(available);
            return new Size(Math.Max(text.DesiredSize.Width, actions.DesiredSize.Width), textHeight + actions.DesiredSize.Height);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            text.Arrange(new Rect(0, 0, finalSize.Width, text.DesiredSize.Height));
            text.Clip = text.DesiredSize.Height > textHeight
                ? new RectangleGeometry(new Rect(0, 0, finalSize.Width, textHeight))
                : null;
            actions.Arrange(new Rect(0, textHeight, finalSize.Width, actions.DesiredSize.Height));
            return finalSize;
        }
    }
}
