using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Yaac.WpfPreview;

public sealed class ScrollGrip : FrameworkElement
{
    public static readonly DependencyProperty AxisProperty = DependencyProperty.Register(nameof(Axis), typeof(Orientation),
        typeof(ScrollGrip), new FrameworkPropertyMetadata(Orientation.Vertical, FrameworkPropertyMetadataOptions.AffectsRender));
    public Orientation Axis { get => (Orientation)GetValue(AxisProperty); set => SetValue(AxisProperty, value); }
    public static readonly DependencyProperty HotProperty = Flag(nameof(Hot));
    public static readonly DependencyProperty DraggingProperty = Flag(nameof(Dragging));
    public bool Hot { get => (bool)GetValue(HotProperty); set => SetValue(HotProperty, value); }
    public bool Dragging { get => (bool)GetValue(DraggingProperty); set => SetValue(DraggingProperty, value); }
    private static DependencyProperty Flag(string name) => DependencyProperty.Register(name, typeof(bool),
        typeof(ScrollGrip), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        var pose = InteractionSurface.GetPose(this);
        bool drag = pose == null ? Dragging : pose is "drag" or "pressed";
        bool hot = pose == null ? Hot : pose is "hover" or "gutterHover";
        var thickness = InteractionSurface.Metric(drag ? "scroll.thumbDrag" : hot ? "scroll.thumbHover" : "scroll.thumbRest");
        var r = Axis == Orientation.Vertical ? new Rect((ActualWidth - thickness) / 2, 0, thickness, ActualHeight)
            : new Rect(0, (ActualHeight - thickness) / 2, ActualWidth, thickness);
        dc.PushOpacity(drag || hot ? 1 : InteractionSurface.Metric("scroll.restAlpha"));
        dc.DrawRoundedRectangle(Palette.Brush("YaacMuted"), null, r, thickness / 2, thickness / 2);
        dc.Pop();
    }
}
