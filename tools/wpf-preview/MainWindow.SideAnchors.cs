using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Yaac.WpfPreview.Views;

namespace Yaac.WpfPreview;

public partial class MainWindow
{
    private string? SideCaptureAnchorId(FrameworkElement element) => element switch
    {
        _ when element == SidebarPane || element == SidebarRail => "shell.sidebar",
        _ when element == AgentsPane.Docked => "agents.dock",
        _ when element == AgentsPane.DockTitle => "agents.title",
        _ when element == AgentsPane.UndockButton => "agents.undock",
        _ when element == AgentsPane.DockButton => "agents.dock-button",
        _ when element == AgentsPane.MarkDock || element == AgentsPane.MarkCard => "agents.mark-read",
        Button { Name: "FoldButton", DataContext: AgentsEntry folded } => "agents.fold." + folded.GroupId,
        _ when element == CaptionAddPane => "titlebar.add-pane",
        _ when element == MinimizeButton => "titlebar.minimize",
        _ when element == MaximizeButton => "titlebar.maximize",
        _ when element == CloseButton => "titlebar.close",
        _ when element == CaptionUpdate => "titlebar.update",
        _ when element == RailWordmark => "sidebar.bar.wordmark",
        _ when element == RailExpand => "sidebar.bar.expand",
        _ when element == railPreview && RailHoverRow is { } preview => "sidebar.row." + preview.Id,
        ScrollGrip grip when AgentsPane.DockRows.IsAncestorOf(grip) && grip.InkBounds.Height > 0 => "agents.scroll",
        _ when element == RailNew => "sidebar.bar.new",
        _ when element == RailBack => "sidebar.bar.back",
        _ when element == RailForward => "sidebar.bar.forward",
        _ when element == RailNeeds => "sidebar.bar.needs",
        _ when element == RailSettings => "sidebar.footer.settings",
        _ when element == RailStatus => "sidebar.footer.status",
        ListBoxItem { Content: SidebarItem { Kind: SidebarItemKind.Row } row } => "sidebar.row." + row.Id,
        ListBoxItem { Content: AgentsEntry { RowId.Length: > 0 } agent } => "agents.row." + agent.RowId,
        Grid { Tag: "Section", DataContext: AgentsEntry section } => "agents.section." + (section.GroupId switch
        {
            "contacts" or "In contact with" => "in-contact",
            "spawnedBy" or "Spawned by" => "spawned-by",
            _ => section.GroupId.ToLowerInvariant(),
        }),
        InteractionSurface { Name: "Header", DataContext: SidebarItem { Kind: SidebarItemKind.Header } group } =>
            "sidebar.group." + group.Id,
        Button { Name: "HeaderAction", DataContext: SidebarItem group }
            when group.State.Primary?.Id.StartsWith("target.retry:", StringComparison.Ordinal) == true =>
            "sidebar.group." + group.Id + ".retry",
        Button { Tag: string id } when id.StartsWith("sidebar.group.", StringComparison.Ordinal) => id,
        Button { Content: SidebarItem { Kind: SidebarItemKind.Row } row } => "sidebar.row." + row.Id,
        _ => SidebarPane.ChromeAnchorId(element),
    };

    private static TextBlock? SideCaptureText(FrameworkElement element, string id) => id switch
    {
        "sidebar.search" => FindNamedElement<TextBlock>(element, "SearchPlaceholder"),
        "sidebar.bar.needs" => FindNamedElement<TextBlock>(element, "NeedsCount") ?? FindNamedElement<TextBlock>(element, "RailNeedsCount"),
        "sidebar.footer.settings" => FindNamedElement<TextBlock>(element, "SettingsLabel"),
        "sidebar.bar.new" or "agents.undock" or "agents.dock-button" => FindSideLabel(element),
        _ when id.StartsWith("sidebar.group.", StringComparison.Ordinal) =>
            FindNamedElement<TextBlock>(element, "ToggleTitle") is { IsVisible: true } toggle ? toggle :
            FindNamedElement<TextBlock>(element, "HeaderTitle") ?? FindSideLabel(element),
        _ when id.StartsWith("agents.section.", StringComparison.Ordinal) => FindNamedElement<TextBlock>(element, "Title"),
        _ when id.StartsWith("sidebar.row.", StringComparison.Ordinal) => FindNamedElement<TextBlock>(element, "Title"),
        _ when element is MenuItem item &&
               AutomationProperties.GetAutomationId(item).StartsWith("live.menu.item.", StringComparison.Ordinal) =>
            item.Header as TextBlock ?? FindSideLabel(element),
        _ when id.StartsWith("menu.header.", StringComparison.Ordinal) => element as TextBlock ?? FindSideLabel(element),
        _ => null,
    };

    private static TextBlock? FindSideLabel(DependencyObject element)
    {
        for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(element); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(element, i);
            if (child is TextBlock { IsVisible: true } text && child is not IconGlyph)
                return text;
            if (FindSideLabel(child) is { } nested)
                return nested;
        }
        return null;
    }
}
