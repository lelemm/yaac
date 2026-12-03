using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Yaac.WpfPreview.Views;

internal static class UsageMeter
{
    internal static double Metric(string name, string fallback) =>
        Application.Current.TryFindResource("Design.usage." + name) is double value
            ? value : InteractionSurface.Metric(fallback);

    internal static FrameworkElement StatusBar(JsonElement account, JsonElement bar, bool compact, bool showText = true)
    {
        string provider = account.Text("label");
        var meter = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = compact ? new Thickness(0, Metric("glyphGap", "space.xs"), 0, 0)
                : new Thickness(0, 0, Metric("itemGap", "space.s"), 0),
            Opacity = account.Flag("stale") ? .55 : 1,
        };
        if (!compact)
        {
            var mark = ProviderMark(account);
            mark.Margin = new Thickness(0, 0, Metric("glyphGap", "space.xs"), 0);
            meter.Children.Add(mark);
        }

        Brush accent = BrushFrom(account.Text("color"));
        var segments = bar.Get("segments").Items().ToArray();
        double size = Metric("segment", "space.xs");
        double gap = Metric("segmentGap", "line.hairline");
        for (int i = 0; i < segments.Length; i++)
        {
            var fill = segments[i].GetDouble();
            meter.Children.Add(new Border
            {
                Width = size, Height = size, CornerRadius = new CornerRadius(gap),
                Margin = new Thickness(0, 0, i + 1 == segments.Length ? 0 : gap, 0),
                VerticalAlignment = VerticalAlignment.Center, Background = fill == 0 ? Palette.Brush("YaacMuted") : accent,
                Opacity = fill == 0 ? .22 : fill,
            });
        }
        if (!compact && showText && bar.Flag("near"))
        {
            var label = new TextBlock { Text = bar.Text("text"), Margin = new Thickness(Metric("textGap", "row.padY"), 0, 0, 0) };
            label.SetResourceReference(TextBlock.FontSizeProperty, "Design.type.caption.size");
            label.SetResourceReference(TextBlock.ForegroundProperty, "YaacFailure");
            meter.Children.Add(label);
        }
        AutomationProperties.SetName(meter, $"{provider} usage · {bar.Text("text")}");
        return meter;
    }

    internal static IEnumerable<(JsonElement Account, JsonElement Bar)> Providers(JsonElement usage) =>
        usage.Items()
            .SelectMany(account => account.Get("bars").Items().Select(bar => (Account: account, Bar: bar)))
            .GroupBy(item => item.Account.Text("label"))
            .Select(group => group.MaxBy(item => Used(item.Bar)));

    internal static FrameworkElement RailBar(JsonElement account, JsonElement bar)
    {
        var cell = new StackPanel
        {
            Height = InteractionSurface.Metric("control.heightSmall"),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        cell.Children.Add(ProviderMark(account));
        cell.Children.Add(StatusBar(account, bar, true));
        return cell;
    }

    private static FrameworkElement ProviderMark(JsonElement account)
    {
        double size = Metric("glyph", "type.caption.size");
        var logo = AgentsRow.ReadLogo(account.Text("logo"));
        Brush ink = BrushFrom(account.Text("logoColor"));
        FrameworkElement mark = logo is not null
            ? new Path { Data = logo, Fill = ink, Stretch = Stretch.Uniform }
            : new IconGlyph { Symbol = "person", FontSize = size, Foreground = ink };
        mark.Width = mark.Height = size;
        mark.VerticalAlignment = VerticalAlignment.Center;
        return mark;
    }

    internal static int Used(JsonElement bar) =>
        bar.Get("percent") is { ValueKind: JsonValueKind.Number } number ? number.GetInt32() : 0;

    private static Brush BrushFrom(string color) => color.Length == 7
        ? (Brush)new BrushConverter().ConvertFromString(color)!
        : Palette.Brush("YaacMuted");
}
