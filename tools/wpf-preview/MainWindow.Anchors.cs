using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using Yaac.WpfPreview.Views;

namespace Yaac.WpfPreview;

public partial class MainWindow
{
    private sealed record CaptureAnchor(double[] visual, double[]? hit, double[]? text);

    private void WriteCaptureAnchors(FrameworkElement root)
    {
        var anchors = new SortedDictionary<string, CaptureAnchor>(StringComparer.Ordinal);
        var viewport = new Rect(root.RenderSize);

        Rect Bounds(FrameworkElement e, Rect local)
        {
            if (e == root) return local;
            if (root.IsAncestorOf(e)) return e.TransformToAncestor(root).TransformBounds(local);
            // WPF menus and the agents card use their own presentation sources.
            return new Rect(root.PointFromScreen(e.PointToScreen(local.TopLeft)),
                root.PointFromScreen(e.PointToScreen(local.BottomRight)));
        }

        static double[] RectValues(Rect r) => [r.X, r.Y, r.Width, r.Height];
        void Walk(DependencyObject node)
        {
            if (node is FrameworkElement element)
            {
                if (!element.IsVisible) return;
                string? id = element switch
                {
                    _ when element == SidebarPane || element == SidebarRail => "shell.sidebar",
                    _ when element == ThreadTitle => "thread.title",
                    _ when element == ThreadLocation => "thread.subtitle",
                    _ when element == TranscriptPane => "thread.transcript",
                    _ when element == ComposerPane => "composer",
                    _ when element == ComposerPane.ControlActions => "composer.controls",
                    _ when element == AgentsPane.Docked => "agents.dock",
                    ModalSurface modal => AutomationProperties.GetAutomationId(modal),
                    ListBoxItem { Content: SidebarItem { Kind: SidebarItemKind.Row } row } => "sidebar.row." + row.Id,
                    ListBoxItem { Content: AgentsEntry { RowId.Length: > 0 } row } => "agents.row." + row.RowId,
                    TranscriptRowView { DataContext: TranscriptRow row } => "transcript.row." + row.Id,
                    MenuItem { Tag: string action } => "menu.item." + action,
                    _ => null
                };
                var automation = AutomationProperties.GetAutomationId(element);
                if (automation.StartsWith("sheet.", StringComparison.Ordinal)) id = automation;
                if (!string.IsNullOrEmpty(id) && element.RenderSize.Width > 0 && element.RenderSize.Height > 0)
                {
                    var rect = Bounds(element, new Rect(element.RenderSize));
                    Rect visible = rect;
                    for (DependencyObject? parent = element; parent is Visual current; parent = VisualTreeHelper.GetParent(current))
                        if (parent is FrameworkElement clip && (clip.ClipToBounds || clip is ScrollContentPresenter))
                            visible.Intersect(Bounds(clip, new Rect(clip.RenderSize)));
                    visible.Intersect(viewport);
                    if (!visible.IsEmpty && visible.Width > 0 && visible.Height > 0)
                    {
                        var label = element as TextBlock ?? (element is ListBoxItem ? NamedTitle(element) : null);
                        double[]? text = null;
                        if (label is not null && label.Text.Length > 0)
                        {
                            var first = label.ContentStart.GetCharacterRect(LogicalDirection.Forward);
                            var last = label.ContentEnd.GetCharacterRect(LogicalDirection.Backward);
                            first.Union(last);
                            if (!first.IsEmpty) text = RectValues(Bounds(label, first));
                        }
                        var hit = element is Control && element.IsHitTestVisible && element.IsEnabled ? RectValues(visible) : null;
                        anchors[id] = new CaptureAnchor(RectValues(rect), hit, text);
                    }
                }
            }
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); ++i)
                Walk(VisualTreeHelper.GetChild(node, i));
        }

        Walk(root);
        foreach (var source in PresentationSource.CurrentSources.OfType<HwndSource>())
            if (source.RootVisual is FrameworkElement other && other != this) Walk(other);
        var output = new { scene = captureScene, theme = captureTheme, viewport = new[] { viewport.Width, viewport.Height }, anchors };
        File.WriteAllText(Path.ChangeExtension(captureFile!, ".anchors.json"), JsonSerializer.Serialize(output,
            new JsonSerializerOptions { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, WriteIndented = true }));
    }

    private static TextBlock? NamedTitle(DependencyObject node)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); ++i)
        {
            var child = VisualTreeHelper.GetChild(node, i);
            if (child is TextBlock { Name: "Title" } title) return title;
            if (NamedTitle(child) is { } nested) return nested;
        }
        return null;
    }
}
