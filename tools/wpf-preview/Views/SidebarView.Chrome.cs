using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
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
        _ when element == SelectionBar && (selected.Count > 0 || notice.Items.Any(action => action.Id == "bulk.dismiss")) => "sidebar.bulk",
        _ => null,
    };

    internal JsonElement CapturePose => lastView.Get("capture");

    internal async Task PrepareCapturePose(bool keyboardMenu)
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
        if (Threads.ItemContainerGenerator.ContainerFromItem(item) is not ListBoxItem anchor) return;
        if (!keyboardMenu)
        {
            OpenItemMenu(item, anchor);
            return;
        }
        var key = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(anchor), Environment.TickCount, Key.Apps)
            { RoutedEvent = Keyboard.PreviewKeyDownEvent };
        anchor.RaiseEvent(key);
        if (!key.Handled || activeMenu is not { IsOpen: true })
            throw new InvalidOperationException("The Apps key did not open the sidebar row menu.");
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
        var menu = new FlatMenu(BarOverflow);
        MenuAnchors.Surface(menu, "sidebar.overflow");
        foreach (var entry in overflow)
        {
            var item = new MenuItem { Header = entry.Label, InputGestureText = entry.Shortcut, IsEnabled = entry.Button.IsEnabled };
            item.Click += (_, _) => entry.Button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, entry.Button));
            menu.Items.Add(item);
        }
        menu.Open();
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
        double pad = InteractionSurface.Metric("space.s");
        double inset = pad - InteractionSurface.Metric("menu.pad");
        var menu = new FlatMenu(anchor) { Width = 300 + 2 * pad };
        menu.SetResourceReference(Control.FontSizeProperty, "Design.type.ui.size");
        MenuAnchors.Surface(menu, "sidebar.usage");

        var body = new StackPanel { Margin = new Thickness(inset, inset, inset, 0) };
        var accounts = usageData.Items().ToArray();
        if (accounts.Length > 0)
            body.Children.Add(MenuAnchors.Heading("sidebar.usage.usage", "Usage"));
        foreach (var account in accounts)
        {
            foreach (var bar in account.Get("bars").Items())
            {
                var value = StatusLabel(bar.Text("text"), caption: true, bar.Flag("near") ? "YaacFailure" : "YaacMuted");
                body.Children.Add(StatusRow(UsageMeter.PopoverProviderMark(account), bar.Text("label"), value,
                    UsageMeter.PopoverBar(account, bar)));
            }
            foreach (string line in account.Text("tooltip").Split('\n', StringSplitOptions.RemoveEmptyEntries))
                body.Children.Add(StatusDetail(line));
            body.Children.Add(new Border { Height = pad });
        }

        body.Children.Add(MenuAnchors.Heading("sidebar.usage.hub", "Hub"));
        bool reachable = statusData.Flag("reachable");
        double iconSize = InteractionSurface.Metric("row.icon");
        var hub = new IconGlyph
        {
            Symbol = reachable ? "connected" : "disconnected",
            FontSize = iconSize,
            Width = iconSize,
            Foreground = Palette.Brush(reachable ? "YaacMuted" : "YaacFailure"),
        };
        string counts = statusData.Text("counts");
        if (counts.Length > 0 && !counts.Contains('↓')) counts += " ↓0";
        body.Children.Add(StatusRow(hub, reachable ? "Hub running" : "The hub cannot be reached",
            StatusLabel(counts, caption: true, "YaacMuted")));

        var targets = statusData.Get("popoverTargets");
        if (targets.ValueKind != JsonValueKind.Array)
            targets = statusData.Get("targets");
        foreach (var target in targets.Items())
            body.Children.Add(StatusDetail(target.GetString() ?? ""));
        menu.Items.Add(body);

        var actions = new List<MenuItem>();
        if (statusData.Get("outdated") is { ValueKind: JsonValueKind.Number } outdated && outdated.GetInt32() > 0)
        {
            var update = new MenuItem
            {
                Header = $"{outdated.GetInt32()} to update",
                ToolTip = "Some of YAAC's components are older than this build. Show them",
            };
            MenuAnchors.Item(update, "status.components");
            update.Click += (_, _) =>
            {
                Command?.Invoke("settings.page", new { id = "About" });
            };
            actions.Add(update);
        }
        if (hubs.ValueKind == JsonValueKind.Object)
            AddLink("hubs.switch", "Switch hub", CreateHubMenu);
        if (ScenesMenu is { } scenes)
            AddLink("shell.story", "Play the story", scenes);

        void AddLink(string id, string label, Func<FrameworkElement, FlatMenu?> destination)
        {
            var link = new MenuItem { Header = label };
            MenuAnchors.Item(link, id);
            link.Click += (_, _) =>
            {
                menu.Close();
                Dispatcher.InvokeAsync(() => destination(anchor)?.Open(), DispatcherPriority.Input);
            };
            actions.Add(link);
        }

        if (actions.Count > 0)
            menu.Items.Add(new Border { Height = pad });
        foreach (var item in actions)
        {
            item.Margin = new Thickness(inset, 0, inset, 0);
            menu.Items.Add(item);
        }
        menu.Items.Add(new Border { Height = inset });
        menu.Open();
    }

    private static FrameworkElement StatusRow(FrameworkElement glyph, string title, TextBlock value, FrameworkElement? meter = null)
    {
        double pad = InteractionSurface.Metric("row.padX");
        double gap = InteractionSurface.Metric("row.gap");
        var row = new DockPanel
        {
            Height = InteractionSurface.Metric("row.one"),
            Margin = new Thickness(pad, 0, pad, 0),
            LastChildFill = false,
        };
        DockPanel.SetDock(value, Dock.Right);
        row.Children.Add(value);
        glyph.Margin = new Thickness(0, 0, gap, 0);
        row.Children.Add(glyph);
        row.Children.Add(StatusLabel(title, caption: false, "YaacText"));
        if (meter is not null)
        {
            meter.Margin = new Thickness(gap, 0, 0, 0);
            row.Children.Add(meter);
        }
        return row;
    }

    private static Border StatusDetail(string text)
    {
        double pad = InteractionSurface.Metric("row.padX");
        return new Border
        {
            Height = InteractionSurface.Metric("type.caption.line"),
            Padding = new Thickness(pad, 0, pad, 0),
            Child = StatusLabel(text, caption: true, "YaacMuted"),
        };
    }

    private static TextBlock StatusLabel(string text, bool caption, string color)
    {
        var label = SymbolText.Label(text);
        label.VerticalAlignment = VerticalAlignment.Center;
        label.TextTrimming = TextTrimming.CharacterEllipsis;
        label.SetResourceReference(TextBlock.ForegroundProperty, color);
        label.SetResourceReference(TextBlock.FontSizeProperty, caption ? "Design.type.caption.size" : "Design.type.ui.size");
        return label;
    }

}
