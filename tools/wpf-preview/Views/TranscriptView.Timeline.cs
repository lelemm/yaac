using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Yaac.WpfPreview.Views;

public sealed class TimelineRail : Canvas
{
    protected override AutomationPeer OnCreateAutomationPeer() => new RailPeer(this);

    private sealed class RailPeer(TimelineRail owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.List;
        protected override string GetClassNameCore() => nameof(TimelineRail);
    }
}

public sealed class TimelineScrollbar : Canvas
{
    protected override AutomationPeer OnCreateAutomationPeer() => new ScrollbarPeer(this);

    private sealed class ScrollbarPeer(TimelineScrollbar owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ScrollBar;
        protected override string GetClassNameCore() => nameof(TimelineScrollbar);
    }
}

public partial class TranscriptView
{
    private sealed record RailCell(Button Hit, Border Ring, int First, int End, int DashFirst, int DashEnd, JsonElement Group);
    private sealed record RailDash(int First, int End, double Y, double BoundaryX, Border? Mark,
        int? Boundary, string Detail, string BoundaryDetail);

    private Prompt[] railEntries = [];
    private RailCell[] railCells = [];
    private RailDash[] railDashes = [];
    private sealed record RailViewport(Size Size, string? First, string? Last, bool AtStart, bool AtEnd);
    private RailViewport? measuredRailViewport;
    private bool railViewportQueued;
    private int railStart, railEnd;
    private Button? earlierPage, laterPage;
    private Button? pointerFocusedPage;
    private (string Direction, int Start)? pageFocusRequest;
    private TimelineScrollbar? railTrack;
    private Border? railThumb;
    private bool railBrowsing;
    private bool pendingRailReveal;
    private int? pendingRailGroup;
    private double? lastDragTop;
    private Rect restThumb, activeThumb;
    private double? railGrab;
    private Size? projectedRailViewport;
    private string? railCursor;
    private int visibleRailPrompt = -1;
    private int? hotDash;
    private bool hotBoundary;
    private bool railKeyboard;
    private bool railGroupOpen;
    private int? captureRailCursor, captureRailGroup;
    private (int Index, string Detail)? captureRailHover;

    private void AttachTimelineViewport(ScrollContentPresenter? next)
    {
        if (ReferenceEquals(viewport, next)) return;
        if (viewport is not null) viewport.SizeChanged -= TimelineViewportChanged;
        viewport = next;
        if (viewport is not null) viewport.SizeChanged += TimelineViewportChanged;
    }

    private void TimelineViewportChanged(object sender, SizeChangedEventArgs args) => MeasureTimelineViewport();

    private void MeasureTimelineViewport()
    {
        if (railViewportQueued || Command is null || Timeline is null || viewport is null
            || string.IsNullOrEmpty(threadId) || railEntries.Length == 0)
            return;
        railViewportQueued = true;
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(ReportTimelineViewport));
    }

    private void ReportTimelineViewport()
    {
        railViewportQueued = false;
        if (pendingPin is not null || Command is null || viewport is null || scroll is null
            || railEntries.Length == 0 || !IsAncestorOf(viewport) || viewport.ActualHeight <= 0)
            return;
        Canvas.SetTop(Timeline, viewport.TranslatePoint(new Point(), TimelineHost).Y + DesignResources.Number("timeline.endInset"));
        var (first, last) = VisiblePromptRange();
        var size = new Size((float)ActualWidth, (float)viewport.ActualHeight);
        var atStart = scroll.VerticalOffset <= 1 && page.Value("older").OptionalText() is null;
        var atEnd = AtBottom() && !historyAway && page.Value("newer").OptionalText() is null;
        var next = new RailViewport(size, first < 0 ? null : prompts[first].Id, last < 0 ? null : prompts[last].Id, atStart, atEnd);
        if (next == measuredRailViewport) return;
        measuredRailViewport = next;
        Command("transcript.timelineViewport", new {
            width = size.Width, height = size.Height, first = next.First, last = next.Last, atStart, atEnd, threadId
        });
    }

    internal bool TimelineCaptureReady => railEntries.Length == 0
        || measuredRailViewport is { } measured && projectedRailViewport == measured.Size;

    private void RailInput(string id, double? value = null) =>
        Command?.Invoke("transcript.timelineRail", new { id, value, threadId });

    private static int RailIndex(JsonElement value) => value.TryGetInt32(out var number) ? number : 0;

    private void RenderTimeline(JsonElement view, bool switched)
    {
        if (switched)
        {
            measuredRailViewport = null;
            railCursor = null;
            railBrowsing = false;
            pendingRailReveal = false;
            pendingRailGroup = null;
            pageFocusRequest = null;
            pointerFocusedPage = null;
            if (railGrab.HasValue) Timeline.ReleaseMouseCapture();
        }
        if (railGroupOpen && Window.GetWindow(this) is MainWindow window) window.DismissDialogMenu();
        ClearTimelineHover();
        var focusedPage = !switched && earlierPage?.IsKeyboardFocused == true && earlierPage != pointerFocusedPage
            ? "earlier"
            : !switched && laterPage?.IsKeyboardFocused == true && laterPage != pointerFocusedPage ? "later" : null;
        var previousStart = railStart;
        var previousViewport = projectedRailViewport;
        if (pageFocusRequest?.Direction != focusedPage) pageFocusRequest = null;
        Timeline.Children.Clear();
        earlierPage = laterPage = null;
        railTrack = null;
        railThumb = null;
        Timeline.Background = null;
        railStart = RailIndex(view.Value("start"));
        railEnd = RailIndex(view.Value("end"));
        railCells = [];
        railDashes = [];
        var bounds = view.Value("bounds").Elements().ToArray();
        projectedRailViewport = bounds.Length == 2 ? new Size(bounds[0].GetSingle(), bounds[1].GetSingle()) : null;
        if (switched || view.TryGetProperty("entries", out _))
            railEntries = view.Value("entries").Elements().Select(marker => new Prompt(marker.Value("id").Text(),
                marker.Value("title").Text(), null, marker.Value("boundary").Flag())).ToArray();
        if (railEntries.Length == 0 || projectedRailViewport is not { } size)
        {
            Timeline.Focusable = false;
            MeasureTimelineViewport();
            return;
        }
        MeasureTimelineViewport();

        captureRailCursor = OptionalRailIndex(view.Value("cursor"));
        captureRailGroup = OptionalRailIndex(view.Value("group"));
        var hover = view.Value("hover");
        captureRailHover = OptionalRailIndex(hover.Value("index")) is { } hoverIndex
            ? (hoverIndex, hover.Value("detail").Text()) : null;
        AutomationProperties.SetName(Timeline, view.Value("label").Text());
        var column = DesignResources.Number("timeline.column");
        var markWidth = view.Value("markWidth").GetDouble();
        Timeline.Width = column;
        Timeline.Height = Math.Max(0, size.Height - 2 * DesignResources.Number("timeline.endInset"));
        var marks = new Canvas { IsHitTestVisible = false };
        if (view.Value("dashes").GetArrayLength() > 0) Timeline.Children.Add(marks);

        railDashes = view.Value("dashes").Elements().Select(dash =>
        {
            var y = dash.Value("y").GetDouble();
            Border? mark = null;
            if (dash.Value("prompt").Flag())
            {
                mark = new Border();
                Canvas.SetLeft(mark, DesignResources.Number("timeline.markLeft"));
                marks.Children.Add(mark);
            }
            var boundaryX = dash.Value("boundaryX").GetDouble();
            int? boundary = null;
            foreach (var index in dash.Value("boundaries").Elements().Select(RailIndex))
            {
                boundary ??= index;
                var hollow = new Border
                {
                    Width = DesignResources.Number("timeline.boundaryWidth"),
                    Height = DesignResources.Number("timeline.boundaryHeight"),
                    Opacity = DesignResources.Number("timeline.mutedBoundary"),
                };
                hollow.SetResourceReference(Border.BorderThicknessProperty, "Design.line.hairline.thickness");
                hollow.SetResourceReference(Border.BorderBrushProperty, "YaacMuted");
                AutomationProperties.SetAutomationId(hollow, "timeline.compaction." + railEntries[index].Id);
                Canvas.SetLeft(hollow, boundaryX);
                Canvas.SetTop(hollow, y - hollow.Height / 2);
                marks.Children.Add(hollow);
            }
            return new RailDash(RailIndex(dash.Value("first")), RailIndex(dash.Value("end")), y, boundaryX,
                mark, boundary, dash.Value("detail").Text(), dash.Value("boundaryDetail").Text());
        }).ToArray();

        railCells = view.Value("cells").Elements().Select(data =>
        {
            var first = RailIndex(data.Value("first"));
            var ring = new Border { IsHitTestVisible = false };
            ring.SetResourceReference(Border.CornerRadiusProperty, "Design.radius.control.corners");
            ring.SetResourceReference(Border.BorderThicknessProperty, "Design.line.focus.thickness");
            var hit = new Button { Style = (Style)FindResource("TimelineCell"), Width = markWidth, Height = data.Value("height").GetDouble(),
                Focusable = false, IsTabStop = false, Cursor = Cursors.Hand, Content = ring };
            var end = RailIndex(data.Value("end"));
            var cell = new RailCell(hit, ring, first, end, RailIndex(data.Value("dashFirst")),
                RailIndex(data.Value("dashEnd")), data.Value("group").Clone());
            AutomationProperties.SetAutomationId(hit, "timeline.cell." + railEntries[first].Id);
            AutomationProperties.SetName(hit, railEntries[first].Title);
            hit.MouseMove += (_, args) => HoverTimeline(cell, args.GetPosition(Timeline));
            hit.Click += (_, _) =>
            {
                Timeline.Focus();
                railKeyboard = false;
                SetTimelineCursor(first);
                if (cell.End - cell.First == 1) ScrollToPrompt(railEntries[first]);
                else OpenTimelineGroup(cell);
            };
            Canvas.SetTop(hit, data.Value("top").GetDouble());
            Timeline.Children.Add(hit);
            return cell;
        }).ToArray();
        Timeline.Focusable = railDashes.Length > 0;
        earlierPage = AddRailPage(view.Value("earlier"), "earlier", view.Value("more").Text());
        laterPage = AddRailPage(view.Value("later"), "later", view.Value("more").Text());
        AddRailScrollbar(view.Value("scrollbar"));
        UpdateTimeline();
        if (focusedPage is not null)
        {
            var replacement = focusedPage == "earlier" ? earlierPage : laterPage;
            var reachedFocusPage = pageFocusRequest?.Start == railStart
                && previousStart != railStart && previousViewport == projectedRailViewport;
            if (replacement is null || previousStart != railStart || previousViewport != projectedRailViewport)
                pageFocusRequest = null;
            if (replacement is not null) replacement.Focus();
            else if (reachedFocusPage && Timeline.Focus())
                SetTimelineCursor(focusedPage == "earlier" ? railStart : railEnd - 1);
        }
        if (pendingRailReveal && Array.FindIndex(railEntries, marker => marker.Id == railCursor) is var cursor
            && cursor >= railStart && cursor < railEnd)
        {
            pendingRailReveal = false;
            if (pendingRailGroup == cursor && Timeline.IsKeyboardFocused &&
                railCells.FirstOrDefault(cell => cell.First <= cursor && cursor < cell.End) is { } group)
                OpenTimelineGroup(group);
            pendingRailGroup = null;
        }
        if (Timeline.IsKeyboardFocused && railDashes.Length > 0 && !pendingRailReveal)
            SetTimelineCursor(TimelineCursor());
    }

    private void ResumeRailFollowing()
    {
        if (!railBrowsing) return;
        railBrowsing = false;
        pageFocusRequest = null;
        RailInput("follow");
    }

    private void BrowseRail(string action, double? value = null, int? focusPageStart = null)
    {
        pageFocusRequest = focusPageStart is { } start ? (action, start) : null;
        railBrowsing = true;
        RailInput(action, value);
    }

    private static Rect RailBounds(JsonElement json)
    {
        var bounds = json.Elements().Select(value => value.GetDouble()).ToArray();
        return new Rect(bounds[0], bounds[1], bounds[2], bounds[3]);
    }

    private static void PositionRailPart(FrameworkElement element, Rect bounds)
    {
        Canvas.SetLeft(element, bounds.X);
        Canvas.SetTop(element, bounds.Y);
        element.Width = bounds.Width;
        element.Height = bounds.Height;
    }

    private Button? AddRailPage(JsonElement data, string direction, string more)
    {
        if (data.ValueKind != JsonValueKind.Object) return null;
        var label = data.Value("label").Text();
        var start = RailIndex(data.Value("start"));
        var button = new Button { Style = (Style)FindResource("TimelinePage"), Content = more, ToolTip = label };
        AutomationProperties.SetAutomationId(button, "timeline." + direction);
        AutomationProperties.SetName(button, label);
        button.MouseEnter += (_, _) => ClearTimelineHover();
        button.PreviewMouseLeftButtonDown += (_, _) =>
        {
            pointerFocusedPage = button;
            pageFocusRequest = null;
        };
        button.LostKeyboardFocus += (_, _) =>
        {
            if (pointerFocusedPage == button) pointerFocusedPage = null;
        };
        button.Click += (_, _) => BrowseRail(direction,
            focusPageStart: button.IsKeyboardFocused && pointerFocusedPage != button ? start : null);
        button.PreviewKeyDown += (_, args) =>
        {
            if (args.Key is not (Key.Enter or Key.Space) || Keyboard.Modifiers != ModifierKeys.None) return;
            args.Handled = true;
            if (args.IsRepeat) return;
            pointerFocusedPage = null;
            BrowseRail(direction, focusPageStart: start);
        };
        PositionRailPart(button, RailBounds(data.Value("bounds")));
        Timeline.Children.Add(button);
        return button;
    }

    private void AddRailScrollbar(JsonElement data)
    {
        if (data.ValueKind != JsonValueKind.Object) return;
        Timeline.Background = Brushes.Transparent;
        railTrack = new TimelineScrollbar { Background = Brushes.Transparent };
        AutomationProperties.SetAutomationId(railTrack, "timeline.scrollbar");
        AutomationProperties.SetName(railTrack, data.Value("label").Text());
        restThumb = RailBounds(data.Value("thumb"));
        activeThumb = RailBounds(data.Value("activeThumb"));
        PositionRailPart(railTrack, RailBounds(data.Value("track")));
        railTrack.MouseEnter += (_, _) => { ClearTimelineHover(); PaintRailScrollbar(); };
        railTrack.MouseLeave += (_, _) => PaintRailScrollbar();
        railTrack.MouseLeftButtonDown += (_, args) =>
        {
            var y = args.GetPosition(Timeline).Y;
            var onThumb = y >= restThumb.Top && y <= restThumb.Bottom;
            if (!Timeline.CaptureMouse()) return;
            railGrab = onThumb ? y - restThumb.Top : restThumb.Height / 2;
            lastDragTop = null;
            if (!onThumb) DragRailTo(y);
            PaintRailScrollbar();
            args.Handled = true;
        };
        Timeline.Children.Add(railTrack);
        railThumb = new Border { IsHitTestVisible = false };
        railThumb.SetResourceReference(Border.BackgroundProperty, "YaacMuted");
        Timeline.Children.Add(railThumb);
        PaintRailScrollbar();
    }

    internal (FrameworkElement Track, FrameworkElement Thumb)? TimelineScrollbarCapture =>
        railTrack is not null && railThumb is not null ? (railTrack, railThumb) : null;

    private void PaintRailScrollbar()
    {
        if (railTrack is null || railThumb is null) return;
        var active = railTrack.IsMouseOver || railGrab.HasValue;
        var bounds = active ? activeThumb : restThumb;
        PositionRailPart(railThumb, bounds);
        railThumb.CornerRadius = new CornerRadius(bounds.Width / 2);
        railThumb.Opacity = active ? 1 : DesignResources.Number("scroll.restAlpha");
    }

    private void DragRailTo(double y)
    {
        if (railGrab is not { } grab || y - grab == lastDragTop) return;
        lastDragTop = y - grab;
        BrowseRail("drag", lastDragTop);
    }

    private void TimelineDrag(object sender, MouseEventArgs args) => DragRailTo(args.GetPosition(Timeline).Y);

    private void TimelineDragEnd(object sender, MouseButtonEventArgs args)
    {
        if (railGrab is null) return;
        Timeline.ReleaseMouseCapture();
        args.Handled = true;
    }

    private void TimelineLostCapture(object sender, MouseEventArgs args)
    {
        railGrab = null;
        lastDragTop = null;
        PaintRailScrollbar();
    }

    private void TimelineWheel(object sender, MouseWheelEventArgs args)
    {
        if (railTrack is null || (Keyboard.Modifiers & ModifierKeys.Control) != 0) return;
        BrowseRail("wheel", WheelPoints(args));
        args.Handled = true;
    }

    private static int? OptionalRailIndex(JsonElement value) =>
        value.ValueKind == JsonValueKind.Number ? value.GetInt32() : null;

    private int TimelineCursor()
    {
        var cursor = Array.FindIndex(railEntries, marker => marker.Id == railCursor);
        if (pendingRailReveal && cursor >= 0) return cursor;
        return Math.Clamp(cursor >= 0 ? cursor : visibleRailPrompt, railStart, Math.Max(railStart, railEnd - 1));
    }

    private void SetTimelineCursor(int index)
    {
        railCursor = railEntries[index].Id;
        AutomationProperties.SetItemStatus(Timeline, railEntries[index].Title);
        PaintTimeline();
    }

    private void TimelineFocusChanged(object sender, KeyboardFocusChangedEventArgs args)
    {
        if (Timeline.IsKeyboardFocused)
        {
            railKeyboard = true;
            if (railEntries.Length > 0) SetTimelineCursor(TimelineCursor());
        }
        PaintTimeline();
    }

    private void TimelineKey(object sender, KeyEventArgs args)
    {
        if (!Timeline.IsKeyboardFocused || Keyboard.Modifiers != ModifierKeys.None || railDashes.Length == 0) return;
        var cursor = TimelineCursor();
        railKeyboard = true;
        var next = args.Key switch
        {
            Key.Up => Math.Max(0, cursor - 1),
            Key.Down => Math.Min(railEntries.Length - 1, cursor + 1),
            Key.Home => 0,
            Key.End => railEntries.Length - 1,
            _ => -1,
        };
        if (next >= 0)
        {
            pendingRailGroup = null;
            SetTimelineCursor(next);
            pendingRailReveal = next < railStart || next >= railEnd;
            if (pendingRailReveal) BrowseRail("reveal", next);
        }
        else if (args.Key == Key.Enter) ScrollToPrompt(railEntries[cursor]);
        else if (args.Key == Key.Space)
        {
            if (railCells.FirstOrDefault(cell => cell.First <= cursor && cursor < cell.End) is { } group)
                OpenTimelineGroup(group);
            else if (pendingRailReveal) pendingRailGroup = cursor;
        }
        else return;
        args.Handled = true;
    }

    private void OpenTimelineGroup(RailCell cell, MainWindow? host = null)
    {
        if ((host ?? Window.GetWindow(this) as MainWindow) is not { Content: FrameworkElement root } window) return;
        ClearTimelineHover();
        var choices = cell.Group.Elements().Skip(1).Select((entry, index) =>
            (entry.Value("id").Text(), Index: cell.First + index)).ToDictionary(choice => choice.Item1, choice => choice.Index);
        var column = DesignResources.Number("timeline.column");
        var origin = cell.Hit.TranslatePoint(new Point(column, -column), root);
        var anchor = new Rect(origin, new Size(cell.Hit.Width, cell.Hit.Height));
        railGroupOpen = true;
        window.OpenDialogMenu(Timeline, "timeline.group", cell.Group, id =>
        {
            if (!choices.TryGetValue(id, out var index)) return;
            SetTimelineCursor(index);
            ScrollToPrompt(railEntries[index]);
        }, leadingCheck: false, onClose: () => railGroupOpen = false, fixedWidth: true, anchor: anchor,
            itemStyle: (Style)FindResource("YaacSettingsMenuItem"));
    }

    private (int First, int Last) VisiblePromptRange()
    {
        var firstVisible = -1;
        var lastVisible = -1;
        foreach (var (row, top, bottom) in RealizedRows())
        {
            if (bottom <= 0 || top >= (panel?.ViewportHeight ?? 0)) continue;
            if (firstVisible < 0) firstVisible = row.Index;
            lastVisible = row.Index;
        }
        var firstPrompt = -1;
        var lastPrompt = -1;
        foreach (var (number, row) in loadedPrompts)
        {
            if (row <= firstVisible || firstPrompt < 0 && row <= lastVisible) firstPrompt = number;
            if (row <= lastVisible) lastPrompt = number;
        }
        return (firstPrompt, lastPrompt);
    }

    private void UpdateTimeline()
    {
        MeasureTimelineViewport();
        if (railDashes.Length == 0) return;
        var (firstPrompt, lastPrompt) = VisiblePromptRange();
        visibleRailPrompt = Array.FindIndex(railEntries, marker => !marker.Boundary &&
            promptNumbers.TryGetValue(marker.Id, out var index) && index == firstPrompt);
        foreach (var dash in railDashes)
        {
            if (dash.Mark is not { } mark) continue;
            mark.Tag = firstPrompt >= 0 && railEntries[dash.First..dash.End].Any(marker => !marker.Boundary &&
                promptNumbers.TryGetValue(marker.Id, out var index) && index >= firstPrompt && index <= lastPrompt);
        }
        PaintTimeline();
    }

    private void PaintTimeline()
    {
        if (railDashes.Length == 0) return;
        int? cursor = captureRailCursor ?? (Timeline.IsKeyboardFocused && railKeyboard ? TimelineCursor() : null);
        foreach (var cell in railCells)
        {
            if (cursor >= cell.First && cursor < cell.End)
                cell.Ring.SetResourceReference(Border.BorderBrushProperty, "YaacFocus");
            else cell.Ring.ClearValue(Border.BorderBrushProperty);
        }
        for (var i = 0; i < railDashes.Length; i++)
        {
            var dash = railDashes[i];
            if (dash.Mark is not { } mark) continue;
            var active = cursor >= dash.First && cursor < dash.End;
            var lit = active || hotDash == i || mark.Tag is true;
            mark.Width = DesignResources.Number(lit ? "timeline.dashLit" : "timeline.dash");
            mark.Height = DesignResources.Number(active ? "line.focus" : "timeline.markStroke");
            mark.Opacity = lit ? 1 : DesignResources.Number("timeline.mutedDash");
            mark.SetResourceReference(Border.BackgroundProperty, active ? "YaacFocus" : lit ? "YaacText" : "YaacMuted");
            Canvas.SetTop(mark, dash.Y - mark.Height / 2);
        }
    }

    private void HoverTimeline(RailCell cell, Point point)
    {
        if (railGroupOpen || cell.DashFirst == cell.DashEnd) return;
        var index = Enumerable.Range(cell.DashFirst, cell.DashEnd - cell.DashFirst)
            .MinBy(i => Math.Abs(point.Y - railDashes[i].Y));
        var dash = railDashes[index];
        var boundary = dash.Boundary.HasValue && point.X >= dash.BoundaryX;
        if (hotDash == index && hotBoundary == boundary) return;
        ShowTimelineCard(index, boundary);
    }

    private void TimelineMouseLeave(object sender, MouseEventArgs args) => ClearTimelineHover();

    private void ClearTimelineHover()
    {
        if (hotDash is null) return;
        hotDash = null;
        TimelineCards.Children.Clear();
        PaintTimeline();
    }

    private void ShowTimelineCard(int index, bool boundary, MainWindow? host = null, string? forcedDetail = null)
    {
        if (index >= railDashes.Length || (host ?? Window.GetWindow(this) as MainWindow)?.Content is not FrameworkElement root) return;
        hotDash = index;
        hotBoundary = boundary;
        PaintTimeline();
        var dash = railDashes[index];
        var label = railEntries[boundary ? dash.Boundary ?? dash.First : dash.First].Title;
        var detail = forcedDetail ?? (boundary ? dash.BoundaryDetail : dash.Detail);
        var body = new StackPanel();
        body.Children.Add(TimelineCardLine(label, "ui", "YaacText"));
        if (detail.Length > 0) body.Children.Add(TimelineCardLine(detail, "caption", "YaacMuted"));
        var plate = new FloatingPlate { Child = body };
        plate.SetResourceReference(Border.PaddingProperty, "Design.space.m.thickness");
        plate.SetResourceReference(Border.BackgroundProperty, "YaacRaised");
        plate.SetResourceReference(Border.CornerRadiusProperty, "Design.radius.card.corners");
        plate.SetResourceReference(FloatingPlate.ShadowInkProperty, "YaacMenuShadow");
        plate.SetResourceReference(FloatingPlate.ShadowOffsetProperty, "Design.depth.menu.y");
        plate.SetResourceReference(FloatingPlate.ShadowFeatherProperty, "Design.depth.menu.blur");
        AutomationProperties.SetAutomationId(plate, "timeline.tooltip");

        var inset = DesignResources.Number("space.s");
        plate.Width = Math.Max(0, Math.Min(DesignResources.Number("menu.width"), root.ActualWidth - 2 * inset));
        plate.Measure(new Size(plate.Width, double.PositiveInfinity));
        var at = Timeline.TranslatePoint(new Point(Timeline.Width + inset, dash.Y), root);
        var x = Math.Clamp(at.X, inset, Math.Max(inset, root.ActualWidth - inset - plate.Width));
        var y = Math.Clamp(at.Y - plate.DesiredSize.Height / 2, inset,
            Math.Max(inset, root.ActualHeight - inset - plate.DesiredSize.Height));
        var origin = root.TranslatePoint(new Point(x, y), TimelineCards);
        TimelineCards.Children.Clear();
        TimelineCards.Children.Add(plate);
        Canvas.SetLeft(plate, origin.X);
        Canvas.SetTop(plate, origin.Y);
    }

    private static TextBlock TimelineCardLine(string label, string type, string ink)
    {
        var text = new TextBlock { Text = label, TextTrimming = TextTrimming.CharacterEllipsis,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight };
        text.SetResourceReference(TextBlock.FontSizeProperty, "Design.type." + type + ".size");
        text.SetResourceReference(TextBlock.LineHeightProperty, "Design.type." + type + ".line");
        text.SetResourceReference(TextBlock.ForegroundProperty, ink);
        return text;
    }

    internal void ApplyTimelineCapturePose(MainWindow window)
    {
        if (captureRailGroup is { } cursor &&
            railCells.FirstOrDefault(cell => cell.First <= cursor && cursor < cell.End) is { } cell)
            OpenTimelineGroup(cell, window);
        else if (captureRailHover is { } hover) ShowTimelineCard(hover.Index, false, window, hover.Detail);
    }
}
