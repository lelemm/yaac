using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Yaac.WpfPreview;

/// Paints the same interaction layer in a live template and in a deterministically posed capture.
public class InteractionSurface : Border
{
    public static readonly DependencyProperty PoseProperty = DependencyProperty.RegisterAttached("Pose",
        typeof(string), typeof(InteractionSurface), new FrameworkPropertyMetadata(null,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));
    public static void SetPose(DependencyObject target, string? value) => target.SetValue(PoseProperty, value);
    public static string? GetPose(DependencyObject target) => (string?)target.GetValue(PoseProperty);

    public static readonly DependencyProperty FilledButtonProperty = DependencyProperty.RegisterAttached(
        "FilledButton", typeof(bool), typeof(InteractionSurface), new PropertyMetadata(false));
    public static bool GetFilledButton(DependencyObject target) => (bool)target.GetValue(FilledButtonProperty);
    public static void SetFilledButton(DependencyObject target, bool value) => target.SetValue(FilledButtonProperty, value);

    public static readonly DependencyProperty SelectedProperty = State(nameof(Selected));
    public static readonly DependencyProperty MultiProperty = State(nameof(Multi));
    public static readonly DependencyProperty UnreadProperty = State(nameof(Unread));
    public static readonly DependencyProperty PreserveInkProperty = State(nameof(PreserveInk));
    public bool PreserveInk { get => (bool)GetValue(PreserveInkProperty); set => SetValue(PreserveInkProperty, value); }
    public static readonly DependencyProperty UnreadDotProperty = State(nameof(UnreadDot));
    public bool UnreadDot { get => (bool)GetValue(UnreadDotProperty); set => SetValue(UnreadDotProperty, value); }
    public static readonly DependencyProperty InvalidProperty = State(nameof(Invalid));
    public static readonly DependencyProperty FocusedProperty = State(nameof(Focused));
    public static readonly DependencyProperty DownProperty = State(nameof(Down));
    public static readonly DependencyProperty EmphasisProperty = State(nameof(Emphasis));
    public static readonly DependencyProperty TabProperty = State(nameof(Tab));
    public bool Tab { get => (bool)GetValue(TabProperty); set => SetValue(TabProperty, value); }
    public bool Selected { get => (bool)GetValue(SelectedProperty); set => SetValue(SelectedProperty, value); }
    public bool Multi { get => (bool)GetValue(MultiProperty); set => SetValue(MultiProperty, value); }
    public bool Unread { get => (bool)GetValue(UnreadProperty); set => SetValue(UnreadProperty, value); }
    public bool Invalid { get => (bool)GetValue(InvalidProperty); set => SetValue(InvalidProperty, value); }
    public bool Focused { get => (bool)GetValue(FocusedProperty); set => SetValue(FocusedProperty, value); }
    public bool Down { get => (bool)GetValue(DownProperty); set => SetValue(DownProperty, value); }
    public bool Emphasis { get => (bool)GetValue(EmphasisProperty); set => SetValue(EmphasisProperty, value); }

    private static DependencyProperty State(string name) => DependencyProperty.Register(name, typeof(bool),
        typeof(InteractionSurface), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    // Resolve the subtree's foreground roles through one disabled ink. Keep backgrounds,
    // focus treatments and toggle opacity independent of text contrast.
    private static readonly string[] InkRoles = ["YaacText", "YaacMuted", "YaacLink", "YaacFailure",
        "YaacWarning", "YaacSuccess", "YaacFast", "YaacUltrafast", "YaacOnAccent"];

    public InteractionSurface()
    {
        SetResourceReference(CornerRadiusProperty, "Design.radius.control.corners");
        IsMouseDirectlyOverChanged += (_, _) => InvalidateVisual();
        MouseEnter += (_, _) => InvalidateVisual();
        MouseLeave += (_, _) => InvalidateVisual();
        IsKeyboardFocusWithinChanged += (_, _) => InvalidateVisual();
        IsEnabledChanged += (_, _) =>
        {
            if (PreserveInk) { InvalidateVisual(); return; }
            foreach (var role in InkRoles)
            {
                if (IsEnabled) Resources.Remove(role);
                else Resources[role] = Palette.Brush("YaacUnavailable");
            }
            if (IsEnabled) ClearValue(TextBlock.ForegroundProperty);
            else SetResourceReference(TextBlock.ForegroundProperty, "YaacUnavailable");
            InvalidateVisual();
        };
        AddHandler(Mouse.PreviewMouseDownEvent, new MouseButtonEventHandler((_, _) => InvalidateVisual()), true);
        AddHandler(Mouse.PreviewMouseUpEvent, new MouseButtonEventHandler((_, _) => InvalidateVisual()), true);
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        string? pose = GetPose(this);
        if (pose is not null)
            for (var parent = VisualTreeHelper.GetParent(this); parent is not null; parent = VisualTreeHelper.GetParent(parent))
            {
                // One forced row focus belongs to the row, not each action inside it.
                if (parent is InteractionSurface) { pose = ""; break; }
                if (parent.ReadLocalValue(PoseProperty) != DependencyProperty.UnsetValue) break;
            }
        bool StateIs(string state, bool live) => pose is null ? live : pose.Split('+').Contains(state);
        bool enabled = IsEnabled && !StateIs("disabled", false);
        bool hover = enabled && StateIs("hover", IsMouseOver);
        bool pressed = enabled && StateIs("pressed", Down || IsMouseOver && Mouse.LeftButton == MouseButtonState.Pressed);
        bool selected = StateIs("selected", Selected) || StateIs("current", false);
        bool multi = enabled && StateIs("multi", Multi);
        bool keyboardRing = TemplatedParent is not MenuItem || FlatMenu.GetShowsKeyboardCursor(this);
        bool focused = enabled && StateIs("focus", keyboardRing && (Focused || IsKeyboardFocusWithin));
        double r = CornerRadius.TopLeft;
        Rect rect = new(RenderSize);
        string? role = (multi || selected) && hover ? "YaacSelectedHover" : multi ? "YaacMulti" :
            pressed ? (Emphasis ? "YaacAccentPressed" : "YaacPressed") :
            selected ? (Tab ? "YaacCanvas" : "YaacSelected") :
            hover ? (Emphasis ? "YaacAccentHover" : "YaacHover") : null;
        if (role != null) dc.DrawRoundedRectangle(Palette.Brush(role), null, rect, r, r);
        bool unread = enabled && !UnreadDot && StateIs("unread", Unread);
        bool invalid = StateIs("invalid", Invalid);
        double focus = Metric("line.focus");
        double hairline = Metric("line.hairline");
        if (focused || invalid)
            Ring(invalid ? "YaacFailure" : Emphasis ? "YaacOnAccent" : "YaacFocus", focused ? focus : hairline,
                focused && Emphasis ? focus : 0);
        if (unread) Ring("YaacUnseen", hairline, focused ? focus : 0);
        if (multi)
        {
            var width = Metric("line.multi");
            double left = (focused ? focus : 0) + (unread ? hairline : 0);
            dc.DrawRoundedRectangle(Palette.Brush("YaacText"), null,
                new Rect(left, 4, width, Math.Max(0, ActualHeight - 8)), width / 2, width / 2);
        }

        void Ring(string color, double width, double inset)
        {
            var stroke = rect;
            stroke.Inflate(-inset - width / 2, -inset - width / 2);
            if (!stroke.IsEmpty) dc.DrawRoundedRectangle(null, new Pen(Palette.Brush(color), width),
                stroke, Math.Max(0, r - inset), Math.Max(0, r - inset));
        }
    }

    internal static double Metric(string name) => (double)Application.Current.FindResource("Design." + name);
}
