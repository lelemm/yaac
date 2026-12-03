using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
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
        Enabled = value.Flag("enabled");
        More = value.Text("more");
        Actions = SidebarAction.ReadList(value.Get("actions"));
        Others = value.Get("others").Items().Select(pr =>
            new Other(pr.Get("number").GetUInt64(), pr.Text("state"), pr.Text("title"), pr.Text("label"), pr.Flag("enabled"))).ToArray();
    }

    internal string Signature { get; }
    internal ulong Number { get; }
    internal string Detail { get; }
    internal string Hint { get; }
    internal bool Enabled { get; }
    internal string More { get; }
    internal IReadOnlyList<SidebarAction> Actions { get; }
    internal IReadOnlyList<Other> Others { get; }

    internal sealed record Other(ulong Number, string State, string Title, string Label, bool Enabled);

    internal static PullRequestBadgeState? Read(JsonElement value) =>
        value.Get("number").ValueKind == JsonValueKind.Number ? new(value) : null;
}

public sealed class PullRequestBadgeEventArgs(string action, ulong number) : EventArgs
{
    public string Action { get; } = action;
    public ulong Number { get; } = number;
}

public enum PrBadgePart { Number, Tail }

public partial class PullRequestBadge : UserControl
{
    public static readonly DependencyProperty BadgeProperty = DependencyProperty.Register(
        nameof(Badge), typeof(PullRequestBadgeState), typeof(PullRequestBadge),
        new PropertyMetadata(null, (d, e) => ((PullRequestBadge)d).UpdateBadge(
            (PullRequestBadgeState?)e.OldValue, (PullRequestBadgeState?)e.NewValue)));

    public static readonly DependencyProperty ThreadIdProperty = DependencyProperty.Register(
        nameof(ThreadId), typeof(string), typeof(PullRequestBadge),
        new PropertyMetadata("", (d, _) => ((PullRequestBadge)d).CloseFlyouts()));

    public static readonly DependencyProperty PartProperty = DependencyProperty.Register(
        nameof(Part), typeof(PrBadgePart), typeof(PullRequestBadge),
        new PropertyMetadata(PrBadgePart.Number, (d, _) => ((PullRequestBadge)d).RenderPart()));

    public static readonly DependencyProperty TailProperty = DependencyProperty.Register(
        nameof(Tail), typeof(string), typeof(PullRequestBadge),
        new PropertyMetadata("", (d, _) => ((PullRequestBadge)d).RenderPart()));

    public PrBadgePart Part { get => (PrBadgePart)GetValue(PartProperty); set => SetValue(PartProperty, value); }
    public string Tail { get => (string)GetValue(TailProperty); set => SetValue(TailProperty, value); }

    private readonly DispatcherTimer closeTimer = new() { Interval = TimeSpan.FromMilliseconds(180) };
    private FlatMenu? menu;
    private FlatMenu? others;

    public PullRequestBadge()
    {
        InitializeComponent();
        closeTimer.Tick += (_, _) =>
        {
            closeTimer.Stop();
            if (!More.IsMouseOver && others is { IsMouseOver: false, IsKeyboardFocusWithin: false })
                others.Close();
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
    internal bool IsFlyoutOpen => others?.IsOpen == true || menu?.IsOpen == true;
    internal bool IsFlyoutFocused => others?.IsKeyboardFocusWithin == true || menu?.IsKeyboardFocusWithin == true;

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
        others?.Close();
        menu?.Close();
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
            if (others?.IsOpen == true && !old.Others.SequenceEqual(badge.Others))
                others?.Close();
            if (menu is { IsOpen: true } open && !old.Actions.SequenceEqual(badge.Actions))
                UpdateMenuItems(open, badge);
        }
        Visibility = badge is null ? Visibility.Collapsed : Visibility.Visible;
        if (badge is null)
            return;

        bool muted = badge.Hint is "merged" or "closed";
        Number.Text = badge.Number.ToString(System.Globalization.CultureInfo.InvariantCulture);
        Number.SetResourceReference(TextBlock.ForegroundProperty, muted ? "YaacMuted" : "YaacText");
        Number.TextDecorations = badge.Hint == "closed" ? TextDecorations.Strikethrough : null;
        Primary.ToolTip = badge.Detail.Tip();
        Primary.IsEnabled = badge.Enabled;
        AutomationProperties.SetName(Primary, $"Open pull request #{Number.Text}");
        AutomationProperties.SetHelpText(Primary, badge.Detail);

        AutomationProperties.SetName(More, $"Other pull requests from this branch ({badge.Others.Count})");
        RenderPart();
    }

    private void RenderPart()
    {
        if (Primary is null || Badge is not { } badge) return;
        bool tail = Part == PrBadgePart.Tail;
        bool hasMore = tail && badge.More.Length > 0 && Tail.Length > 0;
        Visibility = !tail || Tail.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        Primary.Visibility = tail ? Visibility.Collapsed : Visibility.Visible;
        TailLabel.Text = Tail;
        TailLabel.Visibility = tail && !hasMore ? Visibility.Visible : Visibility.Collapsed;
        More.Visibility = hasMore ? Visibility.Visible : Visibility.Collapsed;
        More.Content = Tail;
    }

    protected override void OnPreviewMouseRightButtonUp(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseRightButtonUp(e);
        OpenMenu(e.GetPosition(this));
        e.Handled = true;
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Key == Key.Escape && others?.IsOpen == true)
        {
            others.Close(restoreFocus: true);
            e.Handled = true;
            return;
        }
        if (e.Key != Key.Apps && !(e.Key == Key.F10 && Keyboard.Modifiers == ModifierKeys.Shift))
            return;
        OpenMenu();
        e.Handled = true;
    }

    private void OpenMenu(Point? pointer = null)
    {
        if (Badge is not { } badge || menu?.IsOpen == true)
            return;
        others?.Close();
        var focus = Part == PrBadgePart.Tail ? More : Primary;
        var opened = new FlatMenu(this, pointer, focus);
        MenuAnchors.Surface(opened, "pr.context");
        UpdateMenuItems(opened, badge);
        opened.Closed += (_, _) =>
        {
            if (menu == opened) menu = null;
            FlyoutChanged?.Invoke(this, EventArgs.Empty);
        };
        menu = opened;
        opened.Open();
        FlyoutChanged?.Invoke(this, EventArgs.Empty);
        Invoke("refresh", badge.Number);
    }

    private void UpdateMenuItems(FlatMenu opened, PullRequestBadgeState badge)
    {
        opened.Items.Clear();
        if (badge.Others.Count > 0)
        {
            var other = new MenuItem { Header = "Other pull requests" };
            MenuAnchors.Item(other, "pr.others");
            other.Click += (_, _) =>
            {
                opened.Close();
                Dispatcher.InvokeAsync(() => OpenOthers(focus: true), DispatcherPriority.Input);
            };
            opened.Items.Add(other);
        }
        foreach (var action in badge.Actions)
        {
            var item = new MenuItem { IsEnabled = action.Enabled, ToolTip = action.ToolTip };
            MenuAnchors.Item(item, "pr." + action.Id);
            SymbolText.SetMenuHeader(item, action.Label);
            ToolTipService.SetShowOnDisabled(item, true);
            item.Click += (_, _) => Invoke(action.Id, badge.Number);
            opened.Items.Add(item);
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
        OpenOthers();
    }

    private void OnMoreLeave(object sender, MouseEventArgs e) => closeTimer.Start();

    private void OnMoreClick(object sender, RoutedEventArgs e)
    {
        OpenOthers(focus: true);
        e.Handled = true;
    }

    internal void OpenOthers(bool focus = false)
    {
        if (others?.IsOpen == true)
        {
            if (focus) others.FocusFirst();
            return;
        }
        if (Badge is not { Others.Count: > 0 } badge || menu?.IsOpen == true)
            return;

        FrameworkElement anchor = More.IsVisible ? More : Primary.IsVisible ? Primary : this;
        var opened = new FlatMenu(anchor)
        {
            FocusOnOpen = focus,
        };
        opened.SetResourceReference(WidthProperty, "Design.menu.width");
        MenuAnchors.Surface(opened, "pr.others");
        opened.Items.Add(MenuAnchors.Heading("pr.others", "Also from this branch"));
        foreach (var other in badge.Others)
        {
            var label = new TextBlock();
            label.TextTrimming = TextTrimming.CharacterEllipsis;
            label.SetResourceReference(TextBlock.FontSizeProperty, "Design.type.ui.size");
            if (other.Title.Length == 0)
            {
                label.Text = other.Label;
            }
            else
            {
                label.Inlines.Add(new Run($"#{other.Number}") { FontWeight = FontWeights.Bold });
                if (other.State.Length > 0)
                {
                    var state = new Run($" · {other.State}");
                    state.SetResourceReference(TextElement.ForegroundProperty, "YaacMuted");
                    label.Inlines.Add(state);
                }
                label.Inlines.Add(new Run($" · {other.Title}"));
            }
            var link = new MenuItem { Header = label, IsEnabled = other.Enabled, ToolTip = other.Label };
            AutomationProperties.SetName(link, other.Label);
            MenuAnchors.Item(link, $"pr.openOther.{other.Number}");
            ToolTipService.SetShowOnDisabled(link, true);
            link.Click += (_, _) => Invoke("openOther", other.Number);
            opened.Items.Add(link);
        }
        others = opened;
        opened.MouseEnter += (_, _) => closeTimer.Stop();
        opened.MouseLeave += OnMoreLeave;
        opened.LostKeyboardFocus += (_, _) => closeTimer.Start();
        opened.Opened += (_, _) => FlyoutChanged?.Invoke(this, EventArgs.Empty);
        opened.Closed += (_, _) =>
        {
            if (others == opened) others = null;
            FlyoutChanged?.Invoke(this, EventArgs.Empty);
        };
        opened.Open();
    }

    private void Invoke(string action, ulong number)
    {
        if (ThreadId.Length > 0)
            Invoked?.Invoke(this, new(action, number));
    }
}
