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
        _ when element == HubBadge => "sidebar.bar.hub",
        _ when element == BackButton => "sidebar.bar.back",
        _ when element == ForwardButton => "sidebar.bar.forward",
        _ when element == NeedsButton => "sidebar.bar.needs",
        _ when element == NewButton => "sidebar.bar.new",
        _ when element == CollapseButton => "sidebar.bar.collapse",
        _ when element == BarOverflow => "sidebar.bar.overflow",
        _ when element == SearchPlate => "sidebar.search",
        _ when element == ClearSearch => "sidebar.search.clear",
        _ when element == OrderButton => "sidebar.search.order",
        _ when element == GroupButton => "sidebar.search.group",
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

    internal void PoseCaptureRow(string threadId, string pose)
    {
        var row = rows.FirstOrDefault(item => item.Id == threadId);
        if (row is not null && Threads.ItemContainerGenerator.ContainerFromItem(row) is ListBoxItem container
            && FindVisualChild<InteractionSurface>(container) is { } surface)
            InteractionSurface.SetPose(surface, pose);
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
        var visible = candidates.Where(candidate => candidate.Button.Visibility == Visibility.Visible).ToArray();
        double required = MeasureWidth(Wordmark) + MeasureWidth(HubBadge) + MeasureWidth(NewButton)
            + MeasureWidth(CollapseButton) + visible.Sum(item => MeasureWidth(item.Button));
        if (required > width)
        {
            overflow.AddRange(visible);
            foreach (var item in visible)
                item.Button.Visibility = Visibility.Collapsed;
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
        var providers = UsageMeter.Providers(usageData)
            .OrderByDescending(item => UsageMeter.Used(item.Bar)).ToArray();

        double pad = UsageMeter.Metric("pad", "space.xs");
        StatusIndicators.Margin = new Thickness(pad, 0, pad, 0);
        StatusIndicators.Children.Clear();
        AddHubMark();
        double available = SidebarFooter.ActualWidth - MeasureWidth(SettingsButton) - StatusButton.Margin.Right;

        for (int i = 0; i < providers.Length; i++)
        {
            var (account, bar) = providers[i];
            StatusIndicators.Children.Insert(i, UsageMeter.StatusBar(account, bar, false, showText: i == 0));
            if (MeasureWidth(StatusIndicators) <= available) continue;
            StatusIndicators.Children.RemoveAt(i);
            if (i == 0 && bar.Flag("near"))
            {
                StatusIndicators.Children.Insert(0, UsageMeter.StatusBar(account, bar, false, showText: false));
                if (MeasureWidth(StatusIndicators) > available) StatusIndicators.Children.RemoveAt(0);
            }
            return;
        }

        var counts = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (string count in statusData.Text("counts").Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var label = new DirectionCount { Count = count };
            label.SetResourceReference(TextBlock.ForegroundProperty, "YaacMuted");
            label.Margin = new Thickness(UsageMeter.Metric("glyphGap", "space.xs"), 0, 0, 0);
            counts.Children.Add(label);
        }
        StatusIndicators.Children.Add(counts);
        if (MeasureWidth(StatusIndicators) > available)
            StatusIndicators.Children.Remove(counts);
    }

    private void AddHubMark()
    {
        bool reachable = statusData.Flag("reachable");
        double size = UsageMeter.Metric("glyph", "type.caption.size");
        StatusIndicators.Children.Add(new IconGlyph
        {
            Symbol = reachable ? "connected" : "disconnected",
            Foreground = Palette.Brush(reachable ? "YaacMuted" : "YaacFailure"),
            FontSize = size,
            Width = size,
        });
    }

    internal void OnStatus(object sender, RoutedEventArgs e)
    {
        if (sender is not Button anchor) return;
        var menu = new ContextMenu();
        var lines = new StackPanel { Margin = new Thickness(12, 4, 12, 8), MaxWidth = 440 };
        string counts = statusData.Text("counts");
        if (counts.Length > 0 && !counts.Contains('↓')) counts += " ↓0";
        var hub = new DockPanel();
        var sync = ChromeCaption(counts);
        sync.Margin = new Thickness(8, 0, 0, 0);
        DockPanel.SetDock(sync, Dock.Right);
        hub.Children.Add(sync);
        hub.Children.Add(ChromeCaption(statusData.Text("detail").Split(" · ", 2)[0]));
        lines.Children.Add(hub);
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
            AddLink("Switch hub", hubsMenu);
        if (ScenesMenu is { } scenes)
            AddLink("Play the story", scenes);

        void AddLink(string label, ContextMenu destination)
        {
            var link = new MenuItem { Header = label };
            link.Click += (_, _) =>
            {
                menu.IsOpen = false;
                Dispatcher.InvokeAsync(() => OpenChromeMenu(destination, anchor, PlacementMode.Top), DispatcherPriority.Input);
            };
            menu.Items.Add(link);
        }

        OpenChromeMenu(menu, anchor, PlacementMode.Top);
    }

    private static TextBlock ChromeCaption(string text)
    {
        var label = SymbolText.Label(text);
        label.VerticalAlignment = VerticalAlignment.Center;
        label.TextWrapping = TextWrapping.Wrap;
        label.SetResourceReference(TextBlock.ForegroundProperty, "YaacMuted");
        label.SetResourceReference(TextBlock.FontSizeProperty, "Design.type.caption.size");
        return label;
    }

    private static void OpenChromeMenu(ContextMenu menu, FrameworkElement target, PlacementMode placement)
    {
        menu.PlacementTarget = target;
        menu.Placement = placement;
        target.ContextMenu = menu;
        RoutedEventHandler? closed = null;
        closed = (_, _) =>
        {
            menu.Closed -= closed;
            if (target.ContextMenu == menu) target.ClearValue(ContextMenuProperty);
        };
        menu.Closed += closed;
        menu.IsOpen = true;
    }
}
