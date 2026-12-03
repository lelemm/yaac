using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Yaac.WpfPreview;

internal enum FlyoutPlacement { Below, Beside }

/// A floating surface in the owner's visual tree. Pointer anchors are in the trigger's coordinates.
public sealed class WindowFlyout : ContentControl
{
    private static readonly DependencyPropertyKey IsAnchorOpenPropertyKey = DependencyProperty.RegisterAttachedReadOnly(
        "IsAnchorOpen", typeof(bool), typeof(WindowFlyout), new PropertyMetadata(false));
    public static readonly DependencyProperty IsAnchorOpenProperty = IsAnchorOpenPropertyKey.DependencyProperty;
    public static bool GetIsAnchorOpen(DependencyObject element) => (bool)element.GetValue(IsAnchorOpenProperty);

    private readonly Point? pointer;
    private readonly FrameworkElement? focusTarget;
    private WindowFlyoutLayer? layer;
    private Rect lastAnchor = Rect.Empty;

    internal WindowFlyout(FrameworkElement anchor, Point? pointer = null, FrameworkElement? focusTarget = null)
    {
        Anchor = anchor;
        this.pointer = pointer;
        this.focusTarget = focusTarget;
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        VerticalContentAlignment = VerticalAlignment.Stretch;
    }

    internal FrameworkElement Anchor { get; }
    internal FlyoutPlacement Placement { get; set; }
    internal bool DismissOnOutsidePress { get; set; } = true;
    internal bool DismissOnEscape { get; set; } = true;
    internal bool IsOpen => layer is not null;
    internal event EventHandler? Opened;
    internal event EventHandler? Closed;

    internal void Open()
    {
        if (!IsOpen && Anchor.IsVisible && Window.GetWindow(Anchor) is MainWindow owner)
            owner.RootMenuLayer.Show(this, owner);
    }

    internal void Close(bool restoreFocus = false) => layer?.Hide(this, restoreFocus);

    internal void Attach(WindowFlyoutLayer host)
    {
        layer = host;
        Anchor.SetValue(IsAnchorOpenPropertyKey, true);
        Anchor.LayoutUpdated += AnchorLayoutUpdated;
        Anchor.IsVisibleChanged += AnchorVisibilityChanged;
        Anchor.IsEnabledChanged += AnchorAvailabilityChanged;
        Anchor.Unloaded += AnchorUnloaded;
        Opened?.Invoke(this, EventArgs.Empty);
    }

    internal void Detach(bool restoreFocus)
    {
        layer = null;
        Anchor.SetValue(IsAnchorOpenPropertyKey, false);
        Anchor.LayoutUpdated -= AnchorLayoutUpdated;
        Anchor.IsVisibleChanged -= AnchorVisibilityChanged;
        Anchor.IsEnabledChanged -= AnchorAvailabilityChanged;
        Anchor.Unloaded -= AnchorUnloaded;
        if (restoreFocus)
            (focusTarget is { IsVisible: true, IsEnabled: true, Focusable: true }
                ? focusTarget : FlatMenuNavigation.EscapeTarget(Anchor))?.Focus();
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void AnchorVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!Anchor.IsVisible) Close();
    }

    private void AnchorAvailabilityChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!Anchor.IsEnabled) Close();
    }

    private void AnchorUnloaded(object sender, RoutedEventArgs e) => Close();

    private void AnchorLayoutUpdated(object? sender, EventArgs e)
    {
        if (layer is { } host && AnchorBounds(host) != lastAnchor)
            host.InvalidateArrange();
    }

    internal Rect AnchorBounds(Visual host)
    {
        if (PresentationSource.FromVisual(Anchor) is not { } source || PresentationSource.FromVisual(host) != source)
            return Rect.Empty;
        var transform = Anchor.TransformToVisual(host);
        return pointer is { } point
            ? new Rect(transform.Transform(point), new Size())
            : transform.TransformBounds(new Rect(Anchor.RenderSize));
    }

    internal void ArrangeAt(WindowFlyoutLayer host, Size viewport, double inset)
    {
        lastAnchor = AnchorBounds(host);
        if (lastAnchor.IsEmpty)
        {
            Arrange(new Rect(new Size()));
            return;
        }

        var width = Math.Min(DesiredSize.Width, Math.Max(0, viewport.Width - 2 * inset));
        var height = Math.Min(DesiredSize.Height, Math.Max(0, viewport.Height - 2 * inset));
        var right = Math.Max(inset, viewport.Width - inset - width);
        var bottom = Math.Max(inset, viewport.Height - inset - height);
        var x = lastAnchor.Left;
        double y;
        if (Placement == FlyoutPlacement.Beside)
        {
            var gap = InteractionSurface.Metric("space.m");
            x = lastAnchor.Right + gap;
            if (x > right) x = lastAnchor.Left - gap - width;
            y = lastAnchor.Top + (lastAnchor.Height - height) / 2;
        }
        else
        {
            var gap = InteractionSurface.Metric("space.xs");
            y = lastAnchor.Bottom + gap;
            if (y > bottom) y = lastAnchor.Top - gap - height;
        }
        Arrange(new Rect(Math.Clamp(x, inset, right), Math.Clamp(y, inset, bottom), width, height));
    }
}
