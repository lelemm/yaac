using System.Windows;
using System.Windows.Controls;
using Yaac.WpfPreview.Views;

namespace Yaac.WpfPreview;

public partial class MainWindow
{
    private string? SideCaptureAnchorId(FrameworkElement element) => element switch
    {
        _ when element == SidebarPane || element == SidebarRail => "shell.sidebar",
        _ when element == AgentsPane.Docked => "agents.dock",
        _ when element == CaptionAddPane => "titlebar.add",
        _ when element == MinimizeButton => "titlebar.minimize",
        _ when element == MaximizeButton => "titlebar.maximize",
        _ when element == CloseButton => "titlebar.close",
        _ when element == CaptionUpdate => "titlebar.update",
        _ when element == RailExpand => "sidebar.bar.expand",
        _ when element == RailNew => "sidebar.bar.new",
        _ when element == RailBack => "sidebar.bar.back",
        _ when element == RailForward => "sidebar.bar.forward",
        _ when element == RailNeeds => "sidebar.bar.needs",
        _ when element == RailSettings => "sidebar.footer.settings",
        _ when element == RailStatus => "sidebar.footer.status",
        ListBoxItem { Content: SidebarItem { Kind: SidebarItemKind.Row } row } => "sidebar.row." + row.Id,
        ListBoxItem { Content: AgentsEntry { RowId.Length: > 0 } agent } => "agents.row." + agent.RowId,
        Grid { Tag: "Section", DataContext: AgentsEntry section } => "agents.section." + section.GroupId,
        ListBoxItem { Content: SidebarItem { Kind: SidebarItemKind.Header, GappedHeader: false } group } =>
            "sidebar.group." + group.Id,
        InteractionSurface { Name: "Header", DataContext: SidebarItem { Kind: SidebarItemKind.Header, GappedHeader: true } group } =>
            "sidebar.group." + group.Id,
        Button { Tag: string id } when id.StartsWith("sidebar.group.", StringComparison.Ordinal) => id,
        Button { Content: SidebarItem { Kind: SidebarItemKind.Row } row } => "sidebar.row." + row.Id,
        _ => SidebarPane.ChromeAnchorId(element),
    };
}
