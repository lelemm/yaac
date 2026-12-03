using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace Yaac.WpfPreview;

/// An application dialog hosted in the window. Its controller owns any pending decision.
internal sealed class ModalSurface : Border
{
    private readonly MainWindow owner;
    private readonly ContentControl body = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch };
    private IInputElement? previousFocus;
    public event CancelEventHandler? Closing;
    public event EventHandler? Closed;

    internal ModalSurface(MainWindow owner, string title, double maxHeight)
    {
        this.owner = owner;
        SetResourceReference(MaxWidthProperty, "Design.depth.dialogForm");
        MaxHeight = maxHeight;
        Width = double.NaN;
        Margin = new Thickness(24);
        SetResourceReference(PaddingProperty, "Design.depth.dialogPad.thickness");
        SetResourceReference(CornerRadiusProperty, "Design.radius.modal.corners");
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Center;
        SetResourceReference(BackgroundProperty, "YaacRaised");
        var heading = new TextBlock
        {
            Text = title, FontSize = 20, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 16)
        };
        heading.SetResourceReference(TextBlock.FontSizeProperty, "Design.type.title.size");
        heading.SetResourceReference(TextBlock.LineHeightProperty, "Design.type.title.line");
        heading.SetResourceReference(MarginProperty, "Design.space.l.bottom");
        DockPanel.SetDock(heading, Dock.Top);
        var stack = new DockPanel();
        stack.Children.Add(heading);
        stack.Children.Add(body);
        Child = stack;
        Focusable = true;
        KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetControlTabNavigation(this, KeyboardNavigationMode.Cycle);
        AutomationProperties.SetName(this, title);
    }

    internal object Content { set => body.Content = value; }
    internal void Show()
    {
        previousFocus = Keyboard.FocusedElement;
        owner.AddModal(this);
        Focus();
    }

    internal void Close()
    {
        var args = new CancelEventArgs();
        Closing?.Invoke(this, args);
        if (args.Cancel) return;
        bool restore = owner.RemoveModal(this);
        if (restore && previousFocus is UIElement { IsEnabled: true, IsVisible: true } element)
            element.Focus();
        Closed?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnKeyDown(KeyEventArgs args)
    {
        base.OnKeyDown(args);
        if (!args.Handled && args.Key == Key.Escape)
        {
            args.Handled = true;
            Close();
        }
    }
}
