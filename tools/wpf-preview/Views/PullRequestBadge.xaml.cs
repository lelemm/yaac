using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Yaac.WpfPreview.Views;

public sealed class PullRequestBadgeState
{
    internal PullRequestBadgeState(JsonElement value)
    {
        Signature = value.GetRawText();
        Number = value.Get("number").GetUInt64();
        Detail = value.Text("detail");
        Hint = value.Text("hint");
        Checks = value.Text("checks");
        Enabled = value.Flag("enabled");
        More = value.Text("more");
        Actions = SidebarAction.ReadList(value.Get("actions"));
        Others = value.Get("others").Items().Select(pr =>
            new Other(pr.Get("number").GetUInt64(), pr.Text("label"), pr.Flag("enabled"))).ToArray();
    }

    internal string Signature { get; }
    internal ulong Number { get; }
    internal string Detail { get; }
    internal string Hint { get; }
    internal string Checks { get; }
    internal bool Enabled { get; }
    internal string More { get; }
    internal IReadOnlyList<SidebarAction> Actions { get; }
    internal IReadOnlyList<Other> Others { get; }

    internal sealed record Other(ulong Number, string Label, bool Enabled);

    internal static PullRequestBadgeState? Read(JsonElement value) =>
        value.Get("number").ValueKind == JsonValueKind.Number ? new(value) : null;
}

public sealed class PullRequestBadgeEventArgs(string action, ulong number) : EventArgs
{
    public string Action { get; } = action;
    public ulong Number { get; } = number;
}

public partial class PullRequestBadge : UserControl
{
    public static readonly DependencyProperty BadgeProperty = DependencyProperty.Register(
        nameof(Badge), typeof(PullRequestBadgeState), typeof(PullRequestBadge),
        new PropertyMetadata(null, (d, e) => ((PullRequestBadge)d).UpdateBadge(
            (PullRequestBadgeState?)e.OldValue, (PullRequestBadgeState?)e.NewValue)));

    public static readonly DependencyProperty ThreadIdProperty = DependencyProperty.Register(
        nameof(ThreadId), typeof(string), typeof(PullRequestBadge),
        new PropertyMetadata("", (d, _) => ((PullRequestBadge)d).CloseFlyouts()));

    public static readonly DependencyProperty InlineLabelProperty = DependencyProperty.Register(
        nameof(InlineLabel), typeof(string), typeof(PullRequestBadge),
        new PropertyMetadata("", (owner, _) => ((PullRequestBadge)owner).ApplyPresentation()));

    public static readonly DependencyProperty InlineAutomationIdProperty = DependencyProperty.Register(
        nameof(InlineAutomationId), typeof(string), typeof(PullRequestBadge), new PropertyMetadata(""));

    public string InlineAutomationId
    {
        get => (string)GetValue(InlineAutomationIdProperty);
        set => SetValue(InlineAutomationIdProperty, value);
    }

    public string InlineLabel
    {
        get => (string)GetValue(InlineLabelProperty);
        set => SetValue(InlineLabelProperty, value);
    }

    private static readonly DoubleCollection Dashes = new([3, 2]);
    private static readonly DoubleCollection Dots = new([1, 1.5]);
    private static readonly Geometry MergeMark = Geometry.Parse("M2,1 V7 M6,1 V2 Q6,4 2,5 M2,1 L1,2 M2,1 L3,2");
    private static readonly Geometry FailingMark = Geometry.Parse("M1,1 L7,7 M1,7 L7,1");
    private static readonly Geometry PendingMark = new EllipseGeometry(new Point(4, 4), 3, 3);

    private readonly DispatcherTimer closeTimer = new() { Interval = TimeSpan.FromMilliseconds(180) };
    private ContextMenu? menu;
    private bool inlineTailVisible = true;
    private bool menuContainsInlineOthers;

    public PullRequestBadge()
    {
        InitializeComponent();
        closeTimer.Tick += (_, _) =>
        {
            closeTimer.Stop();
            if (!More.IsMouseOver && !OtherPanel.IsMouseOver && !OtherPanel.IsKeyboardFocusWithin)
                Others.IsOpen = false;
        };
        Unloaded += (_, _) => CloseFlyouts();
        IsVisibleChanged += (_, _) =>
        {
            if (!IsVisible)
                CloseFlyouts();
        };
    }

    public PullRequestBadgeState? Badge
    {
        get => (PullRequestBadgeState?)GetValue(BadgeProperty);
        set => SetValue(BadgeProperty, value);
    }

    public string ThreadId
    {
        get => (string)GetValue(ThreadIdProperty);
        set => SetValue(ThreadIdProperty, value);
    }

    public event EventHandler<PullRequestBadgeEventArgs>? Invoked;
    public event EventHandler? FlyoutChanged;
    internal bool IsFlyoutOpen => Others.IsOpen || menu?.IsOpen == true;
    internal bool IsFlyoutFocused => OtherPanel.IsKeyboardFocusWithin || menu?.IsKeyboardFocusWithin == true;

    internal static bool IsSource(object source)
    {
        for (var current = source as DependencyObject; current is not null; current = current is Visual
                 ? VisualTreeHelper.GetParent(current) : LogicalTreeHelper.GetParent(current))
        {
            if (current is PullRequestBadge)
                return true;
        }
        return false;
    }

    internal void CloseFlyouts()
    {
        closeTimer.Stop();
        Others.IsOpen = false;
        if (menu is { } open)
            open.IsOpen = false;
    }

    private void UpdateBadge(PullRequestBadgeState? old, PullRequestBadgeState? badge)
    {
        if (old?.Signature == badge?.Signature)
            return;
        if (old is null || badge is null || old.Number != badge.Number)
        {
            CloseFlyouts();
        }
        else
        {
            if (!old.Others.SequenceEqual(badge.Others))
            {
                Others.IsOpen = false;
                // The open fallback captures the previous branch PRs in its click handlers.
                if (menuContainsInlineOthers && menu is { IsOpen: true } staleMenu)
                {
                    staleMenu.IsOpen = false;
                    if (badge.Enabled && Primary.IsVisible)
                        Primary.Focus();
                }
            }
            if (menu is { IsOpen: true } open && !old.Actions.SequenceEqual(badge.Actions))
                UpdateMenuItems(open, badge);
        }
        Visibility = badge is null ? Visibility.Collapsed : Visibility.Visible;
        if (badge is null)
            return;

        bool muted = badge.Hint is "merged" or "closed";
        Number.SetResourceReference(TextBlock.ForegroundProperty, muted ? "YaacMuted" : "YaacText");
        Number.TextDecorations = badge.Hint == "closed" ? TextDecorations.Strikethrough : null;
        Outline.StrokeDashArray = badge.Hint == "draft" ? Dashes : null;
        Outline.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty,
            badge.Hint == "draft" ? "YaacMuted" : "YaacRule");
        Mark.Data = badge.Hint == "merged" ? MergeMark : badge.Checks switch
        {
            "failing" => FailingMark,
            "pending" => PendingMark,
            _ => null,
        };
        Mark.StrokeDashArray = ReferenceEquals(Mark.Data, PendingMark) ? Dots : null;
        Primary.ToolTip = badge.Detail.Tip();
        Primary.IsEnabled = badge.Enabled;
        AutomationProperties.SetName(Primary, $"Open pull request #{badge.Number}");
        AutomationProperties.SetHelpText(Primary, badge.Detail);

        More.Content = badge.More;
        AutomationProperties.SetName(More, $"Other pull requests from this branch ({badge.Others.Count})");
        ApplyPresentation();
    }

    private void ApplyPresentation()
    {
        if (Badge is not { } badge)
            return;
        bool inline = !string.IsNullOrEmpty(InlineLabel);
        string number = badge.Number.ToString(System.Globalization.CultureInfo.InvariantCulture);
        Number.Text = inline ? InlineLabel : number;
        Number.Margin = inline ? new Thickness() : new Thickness(4, 0, 0, 0);
        Number.FontWeight = inline ? FontWeights.Bold : FontWeights.Normal;
        Outline.Opacity = inline ? 0 : 1;
        Prefix.Visibility = inline ? Visibility.Collapsed : Visibility.Visible;
        Primary.HorizontalContentAlignment = inline ? HorizontalAlignment.Left : HorizontalAlignment.Center;
        ApplyTailVisibility(badge, inline);
        var style = (Style)FindResource(inline ? "InlineBadgeButton" : "BadgeButton");
        Primary.Style = More.Style = style;
        if (inline)
            More.SetResourceReference(MarginProperty, "Design.space.xs.left");
        else
            More.ClearValue(MarginProperty);
    }

    // Hidden parts retain their unrounded desired widths so the parent can fit them on a resize.
    internal (double Number, double Tail) MeasureInlineParts(Size available)
    {
        Measure(available);
        if (Badge is null)
            return (0, 0);
        return (Number.DesiredSize.Width, Math.Max(0, DesiredSize.Width - Number.DesiredSize.Width));
    }

    internal void SetInlineTailVisible(bool visible)
    {
        if (inlineTailVisible == visible)
            return;
        inlineTailVisible = visible;
        if (Badge is { } badge)
            ApplyTailVisibility(badge, !string.IsNullOrEmpty(InlineLabel));
    }

    private void ApplyTailVisibility(PullRequestBadgeState badge, bool inline)
    {
        var optional = !inline || inlineTailVisible ? Visibility.Visible : Visibility.Hidden;
        if (optional == Visibility.Hidden && More.IsKeyboardFocusWithin)
            Primary.Focus();
        if (optional == Visibility.Hidden && Others.IsOpen)
        {
            if (OtherPanel.IsKeyboardFocusWithin)
                Primary.Focus();
            Others.IsOpen = false;
        }
        Mark.Visibility = Mark.Data is null ? Visibility.Collapsed : optional;
        More.Visibility = badge.More.Length == 0 ? Visibility.Collapsed : optional;
        MoreRule.Visibility = inline ? Visibility.Collapsed : More.Visibility;
    }

    protected override void OnPreviewMouseRightButtonUp(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseRightButtonUp(e);
        OpenMenu(PlacementMode.MousePoint);
        e.Handled = true;
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Key == Key.Escape && Others.IsOpen)
        {
            if (OtherPanel.IsKeyboardFocusWithin)
                More.Focus();
            Others.IsOpen = false;
            e.Handled = true;
            return;
        }
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key != Key.Apps && !(key == Key.F10 && Keyboard.Modifiers == ModifierKeys.Shift))
            return;
        OpenMenu(PlacementMode.Bottom);
        e.Handled = true;
    }

    private void OpenMenu(PlacementMode placement)
    {
        if (Badge is not { } badge || menu?.IsOpen == true)
            return;
        Others.IsOpen = false;
        bool inlineKeyboard = placement == PlacementMode.Bottom && !string.IsNullOrEmpty(InlineLabel);
        var opened = new ContextMenu { PlacementTarget = inlineKeyboard ? Primary : this, Placement = placement };
        UpdateMenuItems(opened, badge);
        if (inlineKeyboard)
        {
            AutomationProperties.SetAutomationId(opened, InlineAutomationId + ".menu");
            Primary.ContextMenu = opened;
            opened.Opened += (_, _) =>
            {
                if (opened.Items.OfType<MenuItem>().FirstOrDefault(item => item.IsEnabled) is { } first)
                    first.Focus();
                else
                    opened.Focus();
            };
            opened.PreviewKeyDown += (_, key) =>
            {
                if (key.Key is not (Key.Home or Key.End) ||
                    opened.Items.OfType<MenuItem>().Any(item => item.IsSubmenuOpen))
                    return;
                var items = opened.Items.OfType<MenuItem>().Where(item => item.IsEnabled);
                var target = key.Key == Key.Home ? items.FirstOrDefault() : items.LastOrDefault();
                if (target is not null)
                    key.Handled = target.Focus();
            };
        }
        opened.Closed += (_, _) =>
        {
            menu = null;
            menuContainsInlineOthers = false;
            if (inlineKeyboard && Primary.ContextMenu == opened)
                Primary.ClearValue(ContextMenuProperty);
            if (inlineKeyboard && Primary.IsVisible && Primary.IsEnabled)
                Primary.Focus();
            FlyoutChanged?.Invoke(this, EventArgs.Empty);
        };
        menu = opened;
        opened.IsOpen = true;
        FlyoutChanged?.Invoke(this, EventArgs.Empty);
        Invoke("refresh", badge.Number);
    }

    private void UpdateMenuItems(ContextMenu opened, PullRequestBadgeState badge)
    {
        opened.Items.Clear();
        menuContainsInlineOthers = false;
        foreach (var action in badge.Actions)
        {
            var item = new MenuItem { Header = action.Label, IsEnabled = action.Enabled, ToolTip = action.ToolTip };
            ToolTipService.SetShowOnDisabled(item, true);
            item.Click += (_, _) => Invoke(action.Id, badge.Number);
            opened.Items.Add(item);
        }
        if (!string.IsNullOrEmpty(InlineLabel) && !inlineTailVisible && badge.Others.Count > 0)
        {
            var others = new MenuItem { Header = OtherHeading.Text };
            AutomationProperties.SetAutomationId(others, InlineAutomationId + ".others");
            foreach (var other in badge.Others)
            {
                var item = new MenuItem { Header = other.Label, IsEnabled = other.Enabled, ToolTip = other.Label };
                ToolTipService.SetShowOnDisabled(item, true);
                item.Click += (_, _) => Invoke("openOther", other.Number);
                others.Items.Add(item);
            }
            opened.Items.Add(others);
            menuContainsInlineOthers = true;
        }
    }

    private void OnPrimary(object sender, RoutedEventArgs e)
    {
        if (Badge is { Enabled: true } badge)
            Invoke("open", badge.Number);
        e.Handled = true;
    }

    private void OnMoreEnter(object sender, MouseEventArgs e)
    {
        closeTimer.Stop();
        if (sender == More)
            OpenOthers();
    }

    private void OnMoreLeave(object sender, MouseEventArgs e) => closeTimer.Start();
    private void OnOtherFocusLost(object sender, KeyboardFocusChangedEventArgs e) => closeTimer.Start();

    private void OnMoreClick(object sender, RoutedEventArgs e)
    {
        OpenOthers();
        OtherLinks.Children.OfType<Button>().FirstOrDefault(link => link.IsEnabled)?.Focus();
        e.Handled = true;
    }

    private void OpenOthers()
    {
        if (Others.IsOpen || Badge is not { Others.Count: > 0 } badge || menu?.IsOpen == true)
            return;
        OtherLinks.Children.Clear();
        foreach (var other in badge.Others)
        {
            var link = new Button
            {
                Padding = new Thickness(5, 1, 5, 1),
                MinHeight = 20,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                IsEnabled = other.Enabled,
                ToolTip = other.Label,
                Content = new TextBlock { Text = other.Label, TextTrimming = TextTrimming.CharacterEllipsis }
            };
            link.SetResourceReference(Control.FontFamilyProperty, YaacFonts.UiResource);
            AutomationProperties.SetName(link, other.Label);
            link.Click += (_, e) =>
            {
                if (OtherPanel.IsKeyboardFocusWithin)
                    More.Focus();
                Others.IsOpen = false;
                Invoke("openOther", other.Number);
                e.Handled = true;
            };
            OtherLinks.Children.Add(link);
        }
        Others.IsOpen = true;
    }

    private void OnOtherKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape)
            return;
        More.Focus();
        Others.IsOpen = false;
        e.Handled = true;
    }

    private void OnPopupChanged(object? sender, EventArgs e) => FlyoutChanged?.Invoke(this, e);

    private void Invoke(string action, ulong number)
    {
        if (ThreadId.Length > 0)
            Invoked?.Invoke(this, new(action, number));
    }
}
