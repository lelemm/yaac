using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Automation;
using System.Windows.Documents;
using Yaac.WpfPreview.Views;

namespace Yaac.WpfPreview;

public partial class MainWindow
{
    private string? headerLinks;
    private string? headerBanners;
    private string? wslNotifications;
    private string headerKey = "";

    private static string MarkGlyph(string mark) => mark switch
    {
        "done" or "failed" or "paused" or "waiting" or "background" => mark,
        "needsYou" => "needs-you",
        _ => "",
    };

    private static Brush MarkColor(string tone) => Palette.Brush(tone switch
    {
        "needsYou" => "YaacWarning",
        "failed" => "YaacFailure",
        "paused" => "YaacWarning",
        "done" => "YaacSuccess",
        "running" => "YaacText",
        _ => "YaacMuted",
    });

    private void RenderHeader(JsonElement shell)
    {
        ThreadTitle.Text = Text(shell, "title");
        var stateLine = shell.Value("stateLine");
        var word = stateLine.Value("state").Text();
        var rest = stateLine.Value("rest").OptionalText() ?? shell.Value("draftTarget").OptionalText() ?? Text(shell, "location");
        ThreadLocation.Inlines.Clear();
        if (word.Length > 0)
            ThreadLocation.Inlines.Add(new Run(word) { Foreground = MarkColor(stateLine.Value("tone").Text()) });
        ThreadLocation.Inlines.Add(new Run(rest));
        if (shell.Value("draftTarget").OptionalText() is { Length: > 0 })
            ThreadLocation.Inlines.Add(new Run(" ·"));
        AutomationProperties.SetName(ThreadLocation, word + rest);
        var mark = Text(shell, "mark");
        var glyph = MarkGlyph(mark);
        ThreadMark.Symbol = glyph.Length == 0 && Flag(shell, "readOnly") ? "lock" : glyph;
        ThreadMark.Foreground = MarkColor(mark);
        var markTip = Text(shell, "markTip");
        ThreadMarkSlot.ToolTip = markTip.Length == 0 ? null : markTip;
        ThreadMarkSlot.Visibility = Flag(shell, "hasThread") ? Visibility.Visible : Visibility.Hidden;
        ThreadSpinner.Visibility = mark == "running" ? Visibility.Visible : Visibility.Collapsed;
        ThreadSpinner.Fast = Flag(shell, "fast");
        ThreadSpinner.Ultrafast = Flag(shell, "ultrafast");
        ThreadSpinner.Foreground = RunningSpinner.Ink(ThreadSpinner.Fast, ThreadSpinner.Ultrafast);
        HeaderBudget.ToolTip = shell.Value("budgetReason").OptionalText();
        HeaderBudget.Visibility = Flag(shell, "budget") ? Visibility.Visible : Visibility.Collapsed;
        headerKey = Text(shell, "threadId");

        if (shell.TryGetProperty("links", out var links) && headerLinks != links.GetRawText())
        {
            headerLinks = links.GetRawText();
            HeaderLinks.Children.Clear();
            foreach (var entry in links.EnumerateArray())
            {
                var id = Text(entry, "id");
                var label = Text(entry, "label");
                var part = new TextBlock
                {
                    LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                    Margin = new Thickness(HeaderLinks.Children.Count == 0 ? 0 : Metric("space.xs"), 0, 0, 0),
                };
                part.SetResourceReference(TextBlock.FontSizeProperty, "Design.type.caption.size");
                part.SetResourceReference(TextBlock.LineHeightProperty, "Design.type.caption.line");
                part.SetResourceReference(TextBlock.ForegroundProperty, "YaacMuted");
                if (id.Length == 0) part.Text = label;
                else
                {
                    var link = new Hyperlink(new Run(label)) { Style = (Style)FindResource("YaacInlineLink") };
                    AutomationProperties.SetName(link, label);
                    link.Click += (_, _) => Send("sidebar.open", new { id });
                    part.Inlines.Add(link);
                }
                HeaderLinks.Children.Add(part);
            }
        }
        if (shell.TryGetProperty("banners", out var banners) && headerBanners != banners.GetRawText())
        {
            headerBanners = banners.GetRawText();
            HeaderBanners.Children.Clear();
            foreach (var entry in banners.EnumerateArray()) AddHeaderBanner(entry);
        }
    }

    private void AddHeaderBanner(JsonElement entry)
    {
        var row = new DockPanel { Margin = new Thickness(12, 7, 12, 7) };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        DockPanel.SetDock(buttons, Dock.Right);
        if (entry.TryGetProperty("actions", out var actions))
        {
            foreach (var action in actions.EnumerateArray())
            {
                var id = Text(action, "id");
                var button = new Button
                {
                    Content = Text(action, "label"), ToolTip = Text(action, "detail"), IsEnabled = Flag(action, "enabled"),
                    Margin = new Thickness(5, 0, 0, 0),
                };
                if (Flag(action, "primary")) button.Style = (Style)FindResource("YaacPrimaryButton");
                ToolTipService.SetShowOnDisabled(button, true);
                button.Click += (_, _) => Send("header.action", new { id, threadId = headerKey });
                if (Flag(action, "busy"))
                    buttons.Children.Add(new RunningSpinner
                    {
                        Width = 14, Height = 14, VerticalAlignment = VerticalAlignment.Center,
                        Foreground = Palette.Brush("YaacMuted"), Margin = new Thickness(6, 0, 0, 0),
                    });
                buttons.Children.Add(button);
            }
        }
        row.Children.Add(buttons);
        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(new TextBlock { Text = Text(entry, "label"), TextWrapping = TextWrapping.Wrap });
        if (Text(entry, "detail") is { Length: > 0 } detail)
            text.Children.Add(new TextBlock { Text = detail, TextWrapping = TextWrapping.Wrap,
                Foreground = Palette.Brush(Flag(entry, "failed") ? "YaacFailure" : "YaacMuted") });
        row.Children.Add(text);
        HeaderBanners.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(6), Background = Palette.Brush("YaacInput"),
            Margin = new Thickness(0, 5, 0, 0), Child = row,
        });
    }

    private void RenderWslNotifications(JsonElement targets)
    {
        var signature = targets.GetRawText();
        if (wslNotifications == signature) return;
        wslNotifications = signature;
        WslNotifications.Children.Clear();
        foreach (var target in targets.EnumerateArray())
        {
            var id = Text(target, "id");
            var body = new StackPanel();
            body.Children.Add(new TextBlock { Text = Text(target, "label"), TextWrapping = TextWrapping.Wrap });
            var start = new Button { Content = "Start it", HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 7, 0, 0) };
            start.Click += (_, _) => Send("shell.startWsl", new { id });
            body.Children.Add(start);
            var card = new Border { CornerRadius = new CornerRadius(6), Padding = new Thickness(12),
                Margin = new Thickness(0, 5, 0, 0), Child = body };
            card.SetResourceReference(Border.BackgroundProperty, "YaacRaised");
            WslNotifications.Children.Add(card);
        }
    }

    private void ContinueClicked(object sender, RoutedEventArgs args) =>
        Send("header.action", new { id = "continue", threadId = headerKey });
}
