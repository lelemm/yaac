using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Media;

namespace Yaac.WpfPreview;

/// Keyboard navigation for a native ContextMenu whose actions are all on one level.
internal static class FlatMenuNavigation
{
    internal static void Register()
    {
        EventManager.RegisterClassHandler(typeof(ContextMenu), ContextMenu.OpenedEvent,
            new RoutedEventHandler((sender, _) =>
            {
                var menu = (ContextMenu)sender;
                if (Flat(menu) && InitialItem(menu) is { } initial) Focus(initial);
            }));
        EventManager.RegisterClassHandler(typeof(ContextMenu), Keyboard.PreviewKeyDownEvent,
            new KeyEventHandler(Navigate));
    }

    private static bool Flat(ContextMenu menu) =>
        !menu.Items.OfType<MenuItem>().Any(item => item.IsVisible && item.HasItems);

    private static void Navigate(object sender, KeyEventArgs e)
    {
        var menu = (ContextMenu)sender;
        if (e.Handled || Keyboard.Modifiers != ModifierKeys.None || !Flat(menu)) return;
        if (e.Key == Key.Escape)
        {
            var target = EscapeTarget(menu.PlacementTarget as FrameworkElement);
            e.Handled = true;
            menu.IsOpen = false;
            // WPF restores the previous keyboard focus during close. A pointer-opened
            // menu may have a different opener, so finish restoration after that pass.
            if (target != null)
                target.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
                {
                    if (!menu.IsOpen && CanFocus(target)) target.Focus();
                }));
            return;
        }
        NavigateItems(menu, e);
    }

    internal static void NavigateItems(ItemsControl menu, KeyEventArgs e)
    {
        if (e.Handled || Keyboard.Modifiers != ModifierKeys.None) return;
        if (e.Key is not (Key.Up or Key.Down or Key.Home or Key.End or Key.Enter or Key.Space))
            return;

        var items = Choices(menu);
        if (items.Length == 0)
            return;
        var index = Array.FindIndex(items, item => item.IsKeyboardFocusWithin);
        if (index < 0 && FocusManager.GetFocusedElement(menu) is MenuItem focused)
            index = Array.IndexOf(items, focused);
        if (e.Key is Key.Enter or Key.Space)
        {
            var choice = index >= 0 ? items[index] : InitialItem(items);
            if (!e.IsRepeat) Invoke(choice);
            e.Handled = true;
            return;
        }

        e.Handled = true;
        var next = e.Key switch
        {
            Key.Home => 0,
            Key.End => items.Length - 1,
            Key.Up => index < 0 ? items.Length - 1 : (index + items.Length - 1) % items.Length,
            _ => (index + 1) % items.Length,
        };
        Focus(items[next]);
    }

    internal static void Invoke(MenuItem item)
    {
        // Use WPF invocation so check state, Click and ICommand stay in their native order.
        if (new MenuItemAutomationPeer(item).GetPattern(PatternInterface.Invoke) is IInvokeProvider invoke)
            invoke.Invoke();
    }

    internal static FrameworkElement? EscapeTarget(FrameworkElement? anchor)
    {
        if (anchor is null || CanFocus(anchor))
            return anchor;

        // Dock rows place the popup on their outer surface. The row's native
        // keyboard target is the action inside that surface.
        if (FirstTabStop(anchor) is { } child)
            return child;
        for (var parent = VisualTreeHelper.GetParent(anchor); parent is not null; parent = VisualTreeHelper.GetParent(parent))
            if (parent is FrameworkElement element && CanFocus(element))
                return element;
        return null;
    }

    private static bool CanFocus(FrameworkElement element) =>
        element.IsVisible && element.IsEnabled && element.Focusable;

    private static FrameworkElement? FirstTabStop(DependencyObject parent)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is FrameworkElement element)
            {
                if (!element.IsVisible || !element.IsEnabled)
                    continue;
                if (element.Focusable && KeyboardNavigation.GetIsTabStop(element))
                    return element;
            }
            if (FirstTabStop(child) is { } nested)
                return nested;
        }
        return null;
    }

    internal static MenuItem? InitialItem(ItemsControl menu)
    {
        var items = Choices(menu);
        return items.Length == 0 ? null : InitialItem(items);
    }

    private static MenuItem InitialItem(MenuItem[] items) =>
        items.FirstOrDefault(item => item.IsChecked) ?? items[0];

    private static MenuItem[] Choices(ItemsControl menu) => menu.Items.OfType<MenuItem>()
        .Where(item => item.IsEnabled && item.Focusable && item.Visibility == Visibility.Visible && !item.HasItems)
        .ToArray();

    internal static void Focus(MenuItem item)
    {
        item.Focus();
        item.BringIntoView();
    }
}
