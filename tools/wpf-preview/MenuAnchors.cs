using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Yaac.WpfPreview;

internal static class MenuAnchors
{
    internal static void Surface(FlatMenu menu, string scope) =>
        AutomationProperties.SetAutomationId(menu, "live.menu.surface." + scope);

    internal static void Item(FrameworkElement element, string action) =>
        AutomationProperties.SetAutomationId(element, "live.menu.item." + action);

    internal static Border Heading(string scope, string text)
    {
        var row = new Border { Child = SymbolText.MenuHeading(text), IsHitTestVisible = false };
        AutomationProperties.SetAutomationId(row, "live.menu.header." + scope);
        return row;
    }
}
