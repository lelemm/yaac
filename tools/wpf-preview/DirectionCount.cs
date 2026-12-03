using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace Yaac.WpfPreview;

/// A signed count with a stable icon face and a caption in the active UI font.
public sealed class DirectionCount : StackPanel
{
    public static readonly DependencyProperty CountProperty = DependencyProperty.Register(
        nameof(Count), typeof(string), typeof(DirectionCount),
        new PropertyMetadata("", (d, _) => ((DirectionCount)d).UpdateCount()));

    public string Count { get => (string)GetValue(CountProperty); set => SetValue(CountProperty, value); }

    private readonly IconGlyph icon = new();
    private readonly TextBlock digits = new() { VerticalAlignment = VerticalAlignment.Center };

    public DirectionCount()
    {
        Orientation = Orientation.Horizontal;
        Visibility = Visibility.Collapsed;
        icon.SetResourceReference(WidthProperty, "Design.type.caption.size");
        icon.SetResourceReference(TextBlock.FontSizeProperty, "Design.type.caption.size");
        digits.SetResourceReference(TextBlock.FontSizeProperty, "Design.type.caption.size");
        digits.Margin = new Thickness(InteractionSurface.Metric("space.hair"), 0, 0, 0);
        Children.Add(icon);
        Children.Add(digits);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new DirectionCountPeer(this);

    private void UpdateCount()
    {
        var count = Count?.Trim() ?? "";
        if (count.Length < 2 || count[0] is not ('↑' or '↓'))
        {
            Visibility = Visibility.Collapsed;
            return;
        }

        icon.Symbol = SymbolText.IconName(count[0])!;
        digits.Text = count[1..];
        AutomationProperties.SetName(this, count);
        Visibility = Visibility.Visible;
    }

    private sealed class DirectionCountPeer(DirectionCount owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;
        protected override List<AutomationPeer>? GetChildrenCore() => null;
    }
}
