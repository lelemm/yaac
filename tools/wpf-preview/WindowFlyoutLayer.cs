using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace Yaac.WpfPreview;

/// Shared window-relative placement and dismissal. The layer has no background so the
/// space between its surfaces stays interactive.
public sealed class WindowFlyoutLayer : Panel
{
    private Window? owner;
    private WindowFlyout? Top => Children.Count == 0 ? null : (WindowFlyout)Children[^1];

    internal bool ContainsKeyboardFocus => IsKeyboardFocusWithin;

    internal void Show(WindowFlyout flyout, Window window)
    {
        while (Top is { } top && !top.IsAncestorOf(flyout.Anchor))
            Hide(top, false);
        if (owner is null)
        {
            owner = window;
            window.PreviewMouseDown += OutsidePress;
            window.Deactivated += OwnerDeactivated;
        }
        Children.Add(flyout);
        UpdateLayout();
        flyout.Attach(this);
    }

    internal void Hide(WindowFlyout flyout, bool restoreFocus)
    {
        var index = Children.IndexOf(flyout);
        if (index < 0) return;
        while (Children.Count - 1 > index)
            Hide(Top!, false);
        Children.Remove(flyout);
        if (Children.Count == 0 && owner is { } window)
        {
            window.PreviewMouseDown -= OutsidePress;
            window.Deactivated -= OwnerDeactivated;
            owner = null;
        }
        flyout.Detach(restoreFocus);
    }

    protected override Size MeasureOverride(Size available)
    {
        var inset = InteractionSurface.Metric("space.s");
        var room = new Size(Math.Max(0, available.Width - 2 * inset), Math.Max(0, available.Height - 2 * inset));
        foreach (WindowFlyout flyout in Children) flyout.Measure(room);
        // This overlay must not contribute to the desired size of its owner.
        return new Size();
    }

    protected override Size ArrangeOverride(Size viewport)
    {
        var inset = InteractionSurface.Metric("space.s");
        foreach (WindowFlyout flyout in Children) flyout.ArrangeAt(this, viewport, inset);
        return viewport;
    }

    internal bool DismissOnEscape(KeyEventArgs e)
    {
        if (e.Handled || e.Key != Key.Escape || Keyboard.Modifiers != ModifierKeys.None
            || Top is not { DismissOnEscape: true } top)
            return false;
        e.Handled = true;
        Hide(top, true);
        return true;
    }

    internal void DismissAll(bool restoreFocus = false)
    {
        if (Children.Count > 0)
            Hide((WindowFlyout)Children[0], restoreFocus);
    }

    private void OutsidePress(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source) return;
        while (Top is { DismissOnOutsidePress: true } top
            && !Contains(top, source) && !Contains(top.Anchor, source))
            Hide(top, false);
    }

    private static bool Contains(DependencyObject root, DependencyObject? source)
    {
        for (var element = source; element is not null; element = ParentOf(element))
            if (ReferenceEquals(root, element)) return true;
        return false;
    }

    internal static DependencyObject? ParentOf(DependencyObject node) => node switch
    {
        Visual or Visual3D => VisualTreeHelper.GetParent(node),
        FrameworkContentElement content => content.Parent ?? ContentOperations.GetParent(content),
        _ => LogicalTreeHelper.GetParent(node),
    };

    private void OwnerDeactivated(object? sender, EventArgs e)
    {
        // Let WPF finish the window's focus transfer before removing a focused
        // menu item. Removing it inside Deactivated can restore this HWND's focus.
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
        {
            if (!ReferenceEquals(owner, sender)) return;
            if (IsKeyboardFocusWithin) Keyboard.ClearFocus();
            DismissAll();
        }));
    }
}
