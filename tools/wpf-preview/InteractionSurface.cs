using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Yaac.WpfPreview;

/// Paints the same interaction layer in a live template and in a deterministically posed capture.
public sealed class InteractionSurface : Border
{
    public static readonly DependencyProperty PoseProperty = DependencyProperty.RegisterAttached("Pose",
        typeof(string), typeof(InteractionSurface), new FrameworkPropertyMetadata(null,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));
    public static void SetPose(DependencyObject target, string? value) => target.SetValue(PoseProperty, value);
    public static string? GetPose(DependencyObject target) => (string?)target.GetValue(PoseProperty);

    public static readonly DependencyProperty SelectedProperty = State(nameof(Selected));
    public static readonly DependencyProperty MultiProperty = State(nameof(Multi));
    public static readonly DependencyProperty UnreadProperty = State(nameof(Unread));
    public static readonly DependencyProperty InvalidProperty = State(nameof(Invalid));
    public static readonly DependencyProperty FocusedProperty = State(nameof(Focused));
    public static readonly DependencyProperty DownProperty = State(nameof(Down));
    public static readonly DependencyProperty EmphasisProperty = State(nameof(Emphasis));
    public bool Selected { get => (bool)GetValue(SelectedProperty); set => SetValue(SelectedProperty, value); }
    public bool Multi { get => (bool)GetValue(MultiProperty); set => SetValue(MultiProperty, value); }
    public bool Unread { get => (bool)GetValue(UnreadProperty); set => SetValue(UnreadProperty, value); }
    public bool Invalid { get => (bool)GetValue(InvalidProperty); set => SetValue(InvalidProperty, value); }
    public bool Focused { get => (bool)GetValue(FocusedProperty); set => SetValue(FocusedProperty, value); }
    public bool Down { get => (bool)GetValue(DownProperty); set => SetValue(DownProperty, value); }
    public bool Emphasis { get => (bool)GetValue(EmphasisProperty); set => SetValue(EmphasisProperty, value); }

    private static DependencyProperty State(string name) => DependencyProperty.Register(name, typeof(bool),
        typeof(InteractionSurface), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    public InteractionSurface()
    {
        SetResourceReference(CornerRadiusProperty, "Design.radius.control.corners");
        IsMouseDirectlyOverChanged += (_, _) => InvalidateVisual();
        MouseEnter += (_, _) => InvalidateVisual();
        MouseLeave += (_, _) => InvalidateVisual();
        IsKeyboardFocusWithinChanged += (_, _) => InvalidateVisual();
        IsEnabledChanged += (_, _) =>
        {
            SetCurrentValue(OpacityProperty, IsEnabled ? 1d : .58d);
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
        bool multi = StateIs("multi", Multi);
        bool focused = enabled && StateIs("focus", Focused || IsKeyboardFocusWithin);
        double r = CornerRadius.TopLeft;
        Rect rect = new(RenderSize);
        Brush? fill = multi ? Palette.Brush("YaacMulti") : pressed ? Palette.Brush("YaacPressed")
            : selected ? Palette.Brush("YaacSelected") : hover ? Palette.Brush("YaacHover") : null;
        if (fill != null)
        {
            if (Emphasis && !selected && !multi)
            {
                dc.PushOpacity(pressed ? .25 : .12);
                dc.DrawRoundedRectangle(Palette.Brush("YaacOnAccent"), null, rect, r, r);
                dc.Pop();
            }
            else dc.DrawRoundedRectangle(fill, null, rect, r, r);
        }
        if (multi)
        {
            var width = Metric("line.multi");
            dc.DrawRoundedRectangle(Palette.Brush("YaacText"), null,
                new Rect(0, 4, width, Math.Max(0, ActualHeight - 8)), width / 2, width / 2);
        }
        bool outline = StateIs("unread", Unread) || StateIs("invalid", Invalid);
        if (outline) Ring(StateIs("invalid", Invalid) ? "YaacFailure" : "YaacUnseen", Metric("line.hairline"), 0);
        if (focused) Ring("YaacFocus", Metric("line.focus"), outline ? Metric("line.focus") : 0);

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
