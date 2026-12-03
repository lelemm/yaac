using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Yaac.WpfPreview;

/// Keyboard navigation for a native ContextMenu whose actions are all on one level.
internal static class FlatMenuNavigation
{
    internal static void Attach(ContextMenu menu, FrameworkElement trigger)
    {
        var restoreTrigger = false;
        menu.Opened += (_, _) =>
        {
            restoreTrigger = false;
            if (InitialItem(menu) is { } initial)
                Focus(initial);
        };
        menu.Closed += (_, _) =>
        {
            if (!restoreTrigger)
                return;

            restoreTrigger = false;
            // ContextMenu restores its previous focus as it closes. Escape specifically
            // returns to the trigger, which may differ after a pointer-opened menu.
            trigger.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                if (!menu.IsOpen && trigger.IsVisible && trigger.IsEnabled && trigger.Focusable)
                    trigger.Focus();
            }));
        };
        menu.PreviewKeyDown += (_, e) =>
        {
            if (Keyboard.Modifiers != ModifierKeys.None)
                return;
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                restoreTrigger = true;
                menu.IsOpen = false;
                return;
            }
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
                if (new MenuItemAutomationPeer(choice).GetPattern(PatternInterface.Invoke) is IInvokeProvider invoke)
                {
                    e.Handled = true;
                    // Use WPF's own invocation path, including commands, check state and
                    // StaysOpenOnClick. Raising Click directly skips those steps.
                    if (!e.IsRepeat)
                        invoke.Invoke();
                }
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
        };
    }

    internal static MenuItem? InitialItem(ContextMenu menu)
    {
        var items = Choices(menu);
        return items.Length == 0 ? null : InitialItem(items);
    }

    private static MenuItem InitialItem(MenuItem[] items) =>
        items.FirstOrDefault(item => item.IsChecked) ?? items[0];

    private static MenuItem[] Choices(ContextMenu menu) => menu.Items.OfType<MenuItem>()
        .Where(item => item.IsEnabled && item.Focusable && item.Visibility == Visibility.Visible && !item.HasItems)
        .ToArray();

    private static void Focus(MenuItem item)
    {
        item.Focus();
        item.BringIntoView();
    }
}
