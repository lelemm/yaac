using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Controls.Primitives;

namespace Yaac.WpfPreview;

/// Native menu-item commands and selection in a window-hosted, one-level menu.
public sealed class FlatMenu : ItemsControl
{
    public static readonly DependencyProperty ReservesCheckSlotProperty = DependencyProperty.RegisterAttached(
        "ReservesCheckSlot", typeof(bool), typeof(FlatMenu),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.Inherits));

    public static bool GetReservesCheckSlot(DependencyObject element) =>
        (bool)element.GetValue(ReservesCheckSlotProperty);

    private static readonly DependencyProperty IsSelectionChoiceProperty = DependencyProperty.RegisterAttached(
        "IsSelectionChoice", typeof(bool), typeof(FlatMenu), new PropertyMetadata(false));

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
    internal static void SetIsSelectionChoice(MenuItem item, bool value) => item.SetValue(IsSelectionChoiceProperty, value);
    internal void Open()
    {
        SetValue(ReservesCheckSlotProperty, Items.OfType<MenuItem>().Any(item =>
            item.Visibility == Visibility.Visible &&
            (item.IsCheckable || item.IsChecked || (bool)item.GetValue(IsSelectionChoiceProperty))));
        flyout.Open();
    }
    internal void Close(bool restoreFocus = false) => flyout.Close(restoreFocus);

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.OriginalSource == this || ItemAt(e.OriginalSource) is not null)
            FlatMenuNavigation.NavigateItems(this, e);
    }

    protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonUp(e);
        if (e.Handled || ItemAt(e.OriginalSource) is not { IsEnabled: true, Focusable: true, HasItems: false } item)
            return;
        e.Handled = true;
        item.Focus();
        FlatMenuNavigation.Invoke(item);
    }

    private MenuItem? ItemAt(object source)
    {
        for (var node = source as DependencyObject; node is not null && node != this; node = WindowFlyoutLayer.ParentOf(node))
        {
            if (node is MenuItem item) return item;
            if (node is TextBoxBase or PasswordBox or ButtonBase) return null;
        }
        return null;
    }

    private void Invoked(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is MenuItem { StaysOpenOnClick: false })
            Close(restoreFocus: IsKeyboardFocusWithin);
    }
}
