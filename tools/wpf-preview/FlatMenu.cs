using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Yaac.WpfPreview;

/// Native menu-item commands and selection in a window-hosted, one-level menu.
public sealed class FlatMenu : ItemsControl
{
    private readonly WindowFlyout flyout;

    internal FlatMenu(FrameworkElement anchor, Point? pointer = null, FrameworkElement? focusTarget = null)
    {
        SetResourceReference(StyleProperty, "YaacFlatMenu");
        Focusable = true;
        FocusManager.SetIsFocusScope(this, true);
        KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle);
        flyout = new WindowFlyout(anchor, pointer, focusTarget) { Content = this };
        flyout.Opened += (_, _) =>
        {
            if (FocusOnOpen) FocusFirst();
            Opened?.Invoke(this, EventArgs.Empty);
        };
        flyout.Closed += (_, _) => Closed?.Invoke(this, EventArgs.Empty);
        AddHandler(MenuItem.ClickEvent, new RoutedEventHandler(Invoked), true);
    }

    internal bool IsOpen => flyout.IsOpen;
    internal bool FocusOnOpen { get; set; } = true;
    internal void FocusFirst()
    {
        if (FlatMenuNavigation.InitialItem(this) is { } item) FlatMenuNavigation.Focus(item);
        else Focus();
    }
    internal event EventHandler? Opened;
    internal event EventHandler? Closed;
    internal void Open() => flyout.Open();
    internal void Close(bool restoreFocus = false) => flyout.Close(restoreFocus);

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        FlatMenuNavigation.NavigateItems(this, e);
    }

    protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonUp(e);
        if (e.Handled) return;
        for (var node = e.OriginalSource as DependencyObject; node is not null && node != this;)
        {
            if (node is MenuItem { IsEnabled: true, Focusable: true, HasItems: false } item)
            {
                e.Handled = true;
                item.Focus();
                FlatMenuNavigation.Invoke(item);
                return;
            }
            node = node is Visual ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node);
        }
    }

    private void Invoked(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is MenuItem { StaysOpenOnClick: false })
            Close(restoreFocus: IsKeyboardFocusWithin);
    }
}
