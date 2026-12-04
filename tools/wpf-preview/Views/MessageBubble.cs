using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Threading;

namespace Yaac.WpfPreview.Views;

internal sealed class MessageBubble : Border
{
    private const string SourceKey = "messageSource";
    private readonly DispatcherTimer confirmClick;
    private TranscriptRow? row;
    private string hover = "";
    private string expanded = "";
    private bool captureHover;
    private bool captureExpanded;
    private Point? press;
    private bool IsExpanded => captureExpanded || row?.State.Expanded.GetValueOrDefault(SourceKey) == true;

    public bool HasSource => row is not null;
    public bool ShowsSource => IsExpanded || captureHover || IsMouseOver || IsKeyboardFocused;
    public string Caption => IsExpanded ? expanded : hover;
    public event Action? SourceChanged;

    public MessageBubble()
    {
        Focusable = false;
        // TranscriptView routes Tab separately from the ListBox's own keyboard scope.
        KeyboardNavigation.SetIsTabStop(this, false);
        confirmClick = new DispatcherTimer(DispatcherPriority.Background, Dispatcher);
        confirmClick.Tick += (_, _) =>
        {
            confirmClick.Stop();
            if (IsLoaded && IsVisible && IsEnabled) ToggleSource();
        };
        AddHandler(PreviewMouseDownEvent, new MouseButtonEventHandler(SourceMouseDown), true);
        AddHandler(PreviewMouseMoveEvent, new MouseEventHandler(SourceMouseMove), true);
        AddHandler(PreviewMouseUpEvent, new MouseButtonEventHandler(SourceMouseUp), true);
    }

    public void BindSource(TranscriptRow? message, JsonElement descriptor)
    {
        var next = descriptor.Value("expanded").Text();
        if (next.Length == 0) message = null;
        if (row != message || expanded != next)
        {
            press = null;
            confirmClick.Stop();
            // Drop focus before a recycled bubble can become another message's tab stop.
            if (row != message && IsKeyboardFocused) Keyboard.ClearFocus();
        }
        row = message;
        hover = descriptor.Value("hover").Text();
        expanded = next;
        captureHover = descriptor.Value("captureHover").Flag();
        captureExpanded = descriptor.Value("captureExpanded").Flag();
        Focusable = HasSource;
        AutomationProperties.SetAutomationId(this, HasSource ? "transcript.source." + row!.ActionId : "");
        AutomationProperties.SetName(this, row?.Prompt ?? "");
        UpdateAutomation();
    }

    private void UpdateAutomation()
    {
        var old = AutomationProperties.GetItemStatus(this);
        var status = IsExpanded ? expanded : hover;
        if (old == status) return;
        AutomationProperties.SetItemStatus(this, status);
        UIElementAutomationPeer.FromElement(this)?.RaisePropertyChangedEvent(
            AutomationElementIdentifiers.ItemStatusProperty, old, status);
    }

    private void ToggleSource()
    {
        if (row is null) return;
        confirmClick.Stop();
        press = null;
        row.State.Expanded[SourceKey] = !IsExpanded;
        UpdateAutomation();
        SourceChanged?.Invoke();
    }

    private bool IsBubbleSurface(MouseEventArgs e)
    {
        var source = e.OriginalSource as DependencyObject;
        if (source is null || !ReferenceEquals(PresentationSource.FromDependencyObject(source), PresentationSource.FromVisual(this))
            || !new Rect(RenderSize).Contains(e.GetPosition(this))
            || TranscriptView.FindAncestor<ButtonBase>(source) is not null
            || TranscriptView.FindAncestor<Hyperlink>(source) is not null)
            return false;
        return TranscriptView.FindAncestor<TranscriptText>(source) is not { } editor
            || !editor.LinkBounds(this).Any(bounds => bounds.Contains(e.GetPosition(this)));
    }

    private void SourceMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (!HasSource) return;
        press = null;
        if (e.ClickCount > 1 || e.ChangedButton != MouseButton.Left)
            confirmClick.Stop();
        else if (confirmClick.IsEnabled)
            ToggleSource();
        if (!e.Handled && e.ChangedButton == MouseButton.Left && e.ClickCount == 1
            && Keyboard.Modifiers == ModifierKeys.None && IsBubbleSurface(e))
            press = e.GetPosition(this);
    }

    private void SourceMouseMove(object sender, MouseEventArgs e)
    {
        if (press.HasValue && (e.Handled || Moved(e)))
            press = null;
    }

    private bool Moved(MouseEventArgs e)
    {
        if (press is not { } origin) return false;
        var point = e.GetPosition(this);
        return Math.Abs(point.X - origin.X) >= SystemParameters.MinimumHorizontalDragDistance
            || Math.Abs(point.Y - origin.Y) >= SystemParameters.MinimumVerticalDragDistance;
    }

    private void SourceMouseUp(object sender, MouseButtonEventArgs e)
    {
        var clicked = press.HasValue && !e.Handled && !Moved(e) && e.ChangedButton == MouseButton.Left
            && Keyboard.Modifiers == ModifierKeys.None && IsBubbleSurface(e);
        press = null;
        if (!clicked) return;
        // Windows supplies the click count and the interval in which a second press can select a word.
        confirmClick.Interval = TimeSpan.FromMilliseconds(GetDoubleClickTime());
        confirmClick.Start();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || !HasSource || !IsKeyboardFocused || Keyboard.Modifiers != ModifierKeys.None
            || e.Key is not (Key.Enter or Key.Space))
            return;
        e.Handled = true;
        if (!e.IsRepeat) ToggleSource();
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new SourcePeer(this);

    private sealed class SourcePeer(MessageBubble owner) : FrameworkElementAutomationPeer(owner), IInvokeProvider
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;
        protected override bool IsControlElementCore() => owner.HasSource;
        protected override bool IsContentElementCore() => owner.HasSource;
        public override object? GetPattern(PatternInterface pattern) =>
            pattern == PatternInterface.Invoke && owner.HasSource ? this : base.GetPattern(pattern);

        public void Invoke()
        {
            if (!owner.IsEnabled) throw new ElementNotEnabledException();
            var message = owner.row;
            owner.Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
            {
                if (owner.IsLoaded && owner.IsEnabled && owner.row == message) owner.ToggleSource();
            });
        }
    }

    [DllImport("user32.dll")]
    private static extern uint GetDoubleClickTime();
}
