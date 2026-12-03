using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

namespace Yaac.WpfPreview.Views;

public partial class SidebarView
{
    private readonly List<(Button Button, string Label, string Shortcut)> overflow = [];
    private int needsCount;
    private JsonElement statusData;
    private JsonElement usageData;

    internal string? ChromeAnchorId(FrameworkElement element) => element switch
    {
        _ when element == Wordmark => "sidebar.bar.wordmark",
        _ when element == BackButton => "sidebar.bar.back",
        _ when element == ForwardButton => "sidebar.bar.forward",
        _ when element == NeedsButton => "sidebar.bar.needs",
        _ when element == NewButton => "sidebar.bar.new",
        _ when element == CollapseButton => "sidebar.bar.collapse",
        _ when element == BarOverflow => "sidebar.bar.overflow",
        _ when element == SearchPlate => "sidebar.search",
        _ when element == ClearSearch => "sidebar.bar.clear",
        _ when element == OrderButton => "sidebar.bar.order",
        _ when element == GroupButton => "sidebar.bar.group",
        _ when element == SettingsButton => "sidebar.footer.settings",
        _ when element == StatusButton => "sidebar.footer.status",
        _ => null,
    };

    internal JsonElement CapturePose => lastView.Get("capture");

    internal async Task PrepareCapturePose()
    {
        var pose = CapturePose;
        var picks = pose.Get("selection").Items().Select(id => id.GetString()).ToHashSet();
        if (picks.Count > 0)
            UpdateSelection(rows.Where(row => picks.Contains(row.Id)).ToHashSet(), notify: false);

        if (pose.Flag("orderMenu"))
        {
            OnOrder(OrderButton, new RoutedEventArgs());
            return;
        }

        string rowMenu = pose.Text("rowMenu");
        string headerMenu = pose.Text("headerMenu");
        var item = items.FirstOrDefault(item => item.Kind switch
        {
            SidebarItemKind.Row => item.Id == rowMenu,
            SidebarItemKind.Header => item.Id == headerMenu,
            _ => false,
        });
        if (item is null) return;
        if (Threads.ItemContainerGenerator.ContainerFromItem(item) is null)
        {
            Threads.ScrollIntoView(item);
            await Dispatcher.InvokeAsync(() => Threads.UpdateLayout(), DispatcherPriority.Loaded);
        }
        if (Threads.ItemContainerGenerator.ContainerFromItem(item) is ListBoxItem anchor)
            OpenItemMenu(item, anchor, PlacementMode.Right);
    }

    internal void SetAttentionCount(int count)
    {
        if (needsCount == count) return;
        needsCount = count;
        NeedsCount.Text = count.ToString();
        UpdateBarOverflow();
    }

    private void OnBarSizeChanged(object sender, SizeChangedEventArgs e) => UpdateBarOverflow();

    private void UpdateBarOverflow()
    {
        if (SidebarBar is null) return;
        double width = SidebarBar.ActualWidth;
        if (width <= 0) return;
        var candidates = new (Button Button, string Label, string Shortcut)[]
        {
            (BackButton, "Back", "Alt+Left"),
            (ForwardButton, "Forward", "Alt+Right"),
            (NeedsButton, "Needs you", "Ctrl+J"),
        };

        overflow.Clear();
        NeedsButton.Visibility = VisibilityOf(needsCount > 0);
        BackButton.Visibility = ForwardButton.Visibility = Visibility.Visible;
        var measuredWidths = candidates.Where(candidate => candidate.Button.Visibility == Visibility.Visible)
            .Select(candidate => (candidate, width: MeasureWidth(candidate.Button))).ToArray();
        double required = MeasureWidth(Wordmark) + MeasureWidth(NewButton) + MeasureWidth(CollapseButton)
            + measuredWidths.Sum(item => item.width);
        if (required > width)
        {
            required += InteractionSurface.Metric("control.height");
            foreach (var item in measuredWidths)
            {
                overflow.Add(item.candidate);
                item.candidate.Button.Visibility = Visibility.Collapsed;
                required -= item.width;
                if (required <= width) break;
            }
        }
        BarOverflow.Visibility = VisibilityOf(overflow.Count > 0);
    }

    private static double MeasureWidth(FrameworkElement control)
    {
        control.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return control.DesiredSize.Width;
    }

    private void OnBarOverflow(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu();
        foreach (var entry in overflow)
        {
            var item = new MenuItem { Header = entry.Label, InputGestureText = entry.Shortcut, IsEnabled = entry.Button.IsEnabled };
            item.Click += (_, _) => entry.Button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, entry.Button));
            menu.Items.Add(item);
        }
        OpenChromeMenu(menu, BarOverflow, PlacementMode.Bottom);
    }

    private void UpdateSearchActions()
    {
        if (GroupButton is null) return;
        bool show = SearchBox.IsEnabled && SearchBox.Text.Length == 0;
        GroupButton.Visibility = VisibilityOf(show && grouping.Items.Count > 0);
        OrderButton.Visibility = VisibilityOf(show && ordering.Items.Count > 0);
    }

    private void RenderStatus(JsonElement status, JsonElement usage)
    {
        if (TranscriptJson.Same(statusData, status) && TranscriptJson.Same(usageData, usage)) return;
        statusData = status.Snapshot();
        usageData = usage.Snapshot();
        UpdateStatusIndicators();
    }

    private void OnFooterSizeChanged(object sender, SizeChangedEventArgs e) => UpdateStatusIndicators();

    private void UpdateStatusIndicators()
    {
        if (StatusIndicators is null || statusData.ValueKind != JsonValueKind.Object) return;
        var providers = UsageMeter.Providers(usageData).ToArray();

        StatusIndicators.Children.Clear();
        foreach (var (account, bar) in providers)
            StatusIndicators.Children.Add(UsageMeter.StatusBar(account, bar, false));
        AddHubMark();
        StatusIndicators.Children.Add(ChromeCaption(statusData.Text("counts")));

        double available = SidebarFooter.ActualWidth - MeasureWidth(SettingsButton);
        if (available > 0 && MeasureWidth(StatusIndicators) <= available) return;
        StatusIndicators.Children.Clear();
        var tightest = providers.OrderByDescending(item => UsageMeter.Used(item.Bar)).FirstOrDefault();
        if (tightest.Bar.ValueKind == JsonValueKind.Object)
            StatusIndicators.Children.Add(UsageMeter.StatusBar(tightest.Account, tightest.Bar, true));
        AddHubMark();
    }

    private void AddHubMark() => StatusIndicators.Children.Add(new IconGlyph
    {
        Symbol = statusData.Flag("reachable") ? "connected" : "disconnected",
        Foreground = Palette.Brush("YaacMuted"),
        FontSize = InteractionSurface.Metric("type.caption.size"),
        Width = InteractionSurface.Metric("type.caption.size"),
        Margin = new Thickness(0, 0, 4, 0),
    });

    internal void OnStatus(object sender, RoutedEventArgs e)
    {
        if (sender is not Button anchor) return;
        var menu = new ContextMenu();
        var lines = new StackPanel { Margin = new Thickness(12, 4, 12, 8), MaxWidth = 440 };
        lines.Children.Add(ChromeCaption(statusData.Text("detail")));
        foreach (var target in statusData.Get("targets").Items())
            lines.Children.Add(ChromeCaption(target.GetString() ?? ""));
        foreach (var account in usageData.Items())
        {
            var text = ChromeCaption($"{account.Text("label")}\n{account.Text("tooltip")}");
            text.Margin = new Thickness(0, 8, 0, 0);
            lines.Children.Add(text);
        }
        menu.Items.Add(lines);

        if (statusData.Get("outdated") is { ValueKind: JsonValueKind.Number } outdated && outdated.GetInt32() > 0)
        {
            var update = new MenuItem { Header = $"{outdated.GetInt32()} to update" };
            update.Click += (_, _) =>
            {
                Command?.Invoke("settings.page", new { id = "About" });
            };
            menu.Items.Add(update);
        }
        if (CreateHubMenu() is { } hubsMenu)
            menu.Items.Add(hubsMenu);
        if (ScenesMenu is { } scenes)
        {
            var play = new MenuItem { Header = "Play the story" };
            var entries = scenes.Items.Cast<object>().ToArray();
            scenes.Items.Clear();
            foreach (var item in entries) play.Items.Add(item);
            menu.Items.Add(play);
            menu.Closed += (_, _) =>
            {
                var children = play.Items.Cast<object>().ToArray();
                play.Items.Clear();
                foreach (var child in children) scenes.Items.Add(child);
            };
        }
        OpenChromeMenu(menu, anchor, PlacementMode.Top);
    }

    private static TextBlock ChromeCaption(string text)
    {
        var label = new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
        label.SetResourceReference(TextBlock.ForegroundProperty, "YaacMuted");
        label.SetResourceReference(TextBlock.FontSizeProperty, "Design.type.caption.size");
        return label;
    }

    private static void OpenChromeMenu(ContextMenu menu, FrameworkElement target, PlacementMode placement)
    {
        menu.PlacementTarget = target;
        menu.Placement = placement;
        target.ContextMenu = menu;
        menu.Closed += (_, _) =>
        {
            if (target.ContextMenu == menu) target.ClearValue(ContextMenuProperty);
        };
        menu.IsOpen = true;
    }
}
