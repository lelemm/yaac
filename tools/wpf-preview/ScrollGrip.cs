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

    private bool IsDragging => InteractionSurface.GetPose(this)?.Contains("pressed") ?? Dragging;
    private bool IsHot => InteractionSurface.GetPose(this)?.Contains("hover") ?? Hot;

    internal Rect InkBounds
    {
        get
        {
            var width = InteractionSurface.Metric(IsDragging ? "scroll.thumbDrag" : IsHot ? "scroll.thumbHover" : "scroll.thumbRest");
            return Axis == Orientation.Vertical ? new Rect((ActualWidth - width) / 2, 0, width, ActualHeight)
                : new Rect(0, (ActualHeight - width) / 2, ActualWidth, width);
        }
    }

    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        Rect ink = InkBounds;
        var radius = Math.Min(ink.Width, ink.Height) / 2;
        dc.PushOpacity(IsDragging || IsHot ? 1 : InteractionSurface.Metric("scroll.restAlpha"));
        dc.DrawRoundedRectangle(Palette.Brush("YaacMuted"), null, ink, radius, radius);
        dc.Pop();
    }
}
