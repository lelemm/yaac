using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Controls.Primitives;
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
            // Native surfaces that still have a separate presentation source use screen coordinates.
            return new Rect(root.PointFromScreen(e.PointToScreen(local.TopLeft)),
                root.PointFromScreen(e.PointToScreen(local.BottomRight)));
        }

        Rect LabelBounds(TextBlock? label)
        {
            if (label == null || !label.IsVisible) return Rect.Empty;
            var ink = label.ContentStart.GetCharacterRect(LogicalDirection.Forward);
            ink.Union(label.ContentEnd.GetCharacterRect(LogicalDirection.Backward));
            // The rendered runs include the generated ellipsis and fractional glyph advances.
            if ((ink.IsEmpty || ink.Width == 0 || (label.TextTrimming != TextTrimming.None && label.TextWrapping == TextWrapping.NoWrap)) &&
                VisualTreeHelper.GetDrawing(label) is { } drawing && GlyphRunBounds(drawing) is { IsEmpty: false } drawn)
            {
                ink = ink.IsEmpty || ink.Width == 0 ? drawn : new Rect(drawn.Left, ink.Top, drawn.Width, ink.Height);
            }
            return ink.IsEmpty || ink.Width <= 0 ? Rect.Empty : Bounds(label, ink);
        }

        static double[] RectValues(Rect r) => [r.X, r.Y, r.Width, r.Height];
        void Walk(DependencyObject node, string? cell = null)
        {
            if (node is FrameworkElement element)
            {
                if (!element.IsVisible) return;
                string? id = element switch
                {
                    _ when element == ThreadTitle => "thread.title",
                    _ when element == SubtitleRow => "thread.subtitle",
                    _ when element == TranscriptPane && TranscriptPane.Rows.IsVisible && headerKey.Length > 0 => "thread.transcript",
                    _ when element == ComposerPane.EditorPlate => "composer",
                    _ when element == ComposerPane.ControlActions => "composer.controls",
                    ModalSurface modal => AutomationProperties.GetAutomationId(modal),
                    TranscriptRowView { DataContext: TranscriptRow row }
                        when row.Data.Value("requestId").OptionalText() is null &&
                             row.Data.Value("requestLocation").Value("requestId").OptionalText() is null
                        => "transcript.row." + row.CaptureId,
                    MenuItem { Tag: string action } => "menu.item." + action,
                    _ => SideCaptureAnchorId(element)
                };
                var automation = AutomationProperties.GetAutomationId(element);
                if (automation.StartsWith("live.", StringComparison.Ordinal)) id = automation[5..];
                if (automation.StartsWith("sheet.", StringComparison.Ordinal)) id = cell = automation;
                if (cell != null)
                {
                    // Production templates also have live ids. Only fixture ids belong
                    // to a sheet, including the named parts below each fixture cell.
                    if (!automation.StartsWith("sheet.", StringComparison.Ordinal)) id = null;
                    if (automation.StartsWith("part.", StringComparison.Ordinal)) id = cell + automation[4..];
                    else if (element is ScrollGrip) id = cell + ".thumb";
                    else if (element.Name == "HeaderAction") id = cell + ".retry";
                    else if (element.Name == "GroupCount" && cell.Contains(".g2.") && element.DataContext is SidebarItem { State.HasToggle: true })
                        id = cell + ".count";
                }
                if (!string.IsNullOrEmpty(id) && element.RenderSize.Width > 0 && element.RenderSize.Height > 0)
                {
                    FrameworkElement visual = element;
                    FrameworkElement hitArea = element is TranscriptActivity activity ? activity.LineHitArea : element;
                    if (element == TranscriptPane && TranscriptPane.ScrollGutter is { } gutter) hitArea = gutter;
                    if (element is TranscriptRowView { DataContext: TranscriptRow { IsActivity: true } } &&
                        FindNamedElement<TranscriptActivity>(element, "") is { } leaf)
                        visual = hitArea = leaf.LineHitArea;
                    if (cell != null && cell.StartsWith("sheet.icons.", StringComparison.Ordinal) && element is Grid)
                        visual = FindNamedElement<IconGlyph>(element, "SampleGlyph") ?? visual;
                    if (cell != null && element is CheckBox check)
                        visual = (check.Template.FindName("Box", check) ?? check.Template.FindName("Track", check)) as FrameworkElement ?? check;
                    if (element is ScrollGrip)
                        for (DependencyObject? p = element; p is Visual; p = VisualTreeHelper.GetParent(p))
                            if (p is ScrollBar bar) { hitArea = bar; break; }
                    var local = visual == ComposerPane.ControlActions ? ComposerPane.OccupiedControlBounds()
                        : visual is ScrollGrip grip ? grip.InkBounds : new Rect(visual.RenderSize);
                    var rect = Bounds(visual, local);
                    Rect visible = rect;
                    for (DependencyObject? parent = element; parent is Visual current; parent = VisualTreeHelper.GetParent(current))
                        if (parent is FrameworkElement clip && (clip.ClipToBounds || clip is ScrollContentPresenter))
                            visible.Intersect(Bounds(clip, new Rect(clip.RenderSize)));
                    visible.Intersect(viewport);
                    if (!visible.IsEmpty && visible.Width > 0 && visible.Height > 0)
                    {
                        var label = (cell == null ? SideCaptureText(element, id) : null) ?? element as TextBlock ?? (element is ListBoxItem || cell != null ? FindNamedElement<TextBlock>(element, "Title") : null);
                        if (id.StartsWith("transcript.row.~worked:", StringComparison.Ordinal))
                            label = FindNamedElement<TextBlock>(visual, "WorkedTitle");
                        bool listRow = cell == null && (id.StartsWith("agents.row.", StringComparison.Ordinal)
                            || id.StartsWith("sidebar.row.", StringComparison.Ordinal));
                        if (element == ComposerPane.ContextMeter) label = ComposerPane.ContextLabel;
                        bool menuCaption = id.StartsWith("menu.header.", StringComparison.Ordinal)
                            || id.StartsWith("menu.footer.", StringComparison.Ordinal);
                        if (cell == null && label == null && (id.StartsWith("menu.item.", StringComparison.Ordinal) || menuCaption))
                            label = FindSideLabel(element);
                        if (cell == null && id.StartsWith("transcript.card.", StringComparison.Ordinal) &&
                            element is Button && !id.Contains(".approval:", StringComparison.Ordinal))
                            label = FindSideLabel(element);
                        if (cell == null && element is Button button && label == null && !id.Contains(".approval:", StringComparison.Ordinal))
                            label = button.Content as TextBlock ?? FindNamedElement<IconGlyph>(button, "");
                        var ink = LabelBounds(label);
                        var originCaption = element is TextBlock && id.StartsWith("transcript.card.", StringComparison.Ordinal)
                            && id.EndsWith(".origin", StringComparison.Ordinal);
                        if (originCaption && label != null)
                        {
                            ink.Intersect(visible);
                            foreach (var link in label.Inlines.OfType<Hyperlink>())
                            {
                                var linkId = AutomationProperties.GetAutomationId(link);
                                if (!linkId.StartsWith("live.", StringComparison.Ordinal)) continue;
                                var range = link.ContentStart.GetCharacterRect(LogicalDirection.Forward);
                                range.Union(link.ContentEnd.GetCharacterRect(LogicalDirection.Backward));
                                var bounds = Bounds(label, range);
                                bounds.Intersect(visible);
                                if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0) continue;
                                var linkRect = RectValues(bounds);
                                var glyphs = link.Inlines.FirstInline!.ContentStart.GetCharacterRect(LogicalDirection.Forward);
                                glyphs.Union(link.Inlines.LastInline!.ContentEnd.GetCharacterRect(LogicalDirection.Backward));
                                var glyphBounds = Bounds(label, glyphs);
                                glyphBounds.Intersect(visible);
                                anchors[linkId[5..]] = new CaptureAnchor(linkRect, linkRect, glyphBounds.IsEmpty ? null : RectValues(glyphBounds));
                            }
                        }
                        if (cell == null && element is Button { Content: DockPanel face } &&
                            (id.StartsWith("composer.controls.", StringComparison.Ordinal) ||
                             id.StartsWith("thread.subtitle.", StringComparison.Ordinal)))
                        {
                            var caption = face.Children.OfType<TextBlock>().Where(block => block is not IconGlyph);
                            if (id.StartsWith("thread.subtitle.", StringComparison.Ordinal)) caption = caption.TakeLast(1);
                            foreach (var block in caption) ink.Union(LabelBounds(block));
                        }
                        if (element == SubtitleRow) ink.Union(LabelBounds(ThreadLocation));
                        if (element is MenuItem { Header: ComposerModelFace model } && model.Children.Count > 0)
                            ink.Union(LabelBounds(model.Children[0] as TextBlock));
                        if (id == "sidebar.bar.needs")
                            ink.Union(LabelBounds(FindNamedElement<IconGlyph>(element, "")));
                        if (listRow || id.StartsWith("transcript.row.", StringComparison.Ordinal) ||
                            id.StartsWith("menu.", StringComparison.Ordinal)) ink.Intersect(visible);
                        var text = ink.IsEmpty ? null : RectValues(ink);
                        bool action = element is ButtonBase or TextBoxBase or ListBoxItem
                            || element is MenuItem && !menuCaption
                            || id == "sidebar.search" || id.StartsWith("sidebar.group.", StringComparison.Ordinal)
                            || element == railPreview;
                        var hit = cell == null && hitArea == visual && hitArea != element ? RectValues(visible) :
                            cell != null || hitArea != element ? RectValues(Bounds(hitArea, new Rect(hitArea.RenderSize))) :
                            action && (element.IsHitTestVisible || !element.IsEnabled) ? RectValues(visible) : null;
                        // The title painter in both renderers reports its shaped text box.
                        bool textAnchor = element == ThreadTitle || originCaption ||
                            (id.StartsWith("transcript.card.", StringComparison.Ordinal) && id.EndsWith(".title", StringComparison.Ordinal));
                        var visualBounds = textAnchor && text != null ? text : RectValues(cell == null ? visible : rect);
                        anchors[id] = new CaptureAnchor(visualBounds, hit, text);
                    }
                }
            }
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); ++i)
                Walk(VisualTreeHelper.GetChild(node, i), cell);
        }

        Walk(root);
        foreach (var source in PresentationSource.CurrentSources.OfType<HwndSource>())
            if (source.RootVisual is FrameworkElement other && other != this) Walk(other);
        var output = new { scene = captureScene, theme = captureTheme, viewport = new[] { viewport.Width, viewport.Height }, anchors };
        File.WriteAllText(Path.ChangeExtension(captureFile!, ".anchors.json"), JsonSerializer.Serialize(output,
            new JsonSerializerOptions { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, WriteIndented = true }));
    }

    private static Rect GlyphRunBounds(Drawing drawing)
    {
        if (drawing is GlyphRunDrawing { GlyphRun: { } run } glyphs)
        {
            if (glyphs.ForegroundBrush is SolidColorBrush { Color.A: 0 }) return Rect.Empty;
            var bounds = run.ComputeAlignmentBox();
            bounds.Offset(run.BaselineOrigin.X, run.BaselineOrigin.Y);
            return bounds;
        }
        if (drawing is not DrawingGroup group) return Rect.Empty;
        Rect combined = Rect.Empty;
        foreach (var child in group.Children) combined.Union(GlyphRunBounds(child));
        return !combined.IsEmpty && group.Transform is { } transform
            ? transform.TransformBounds(combined) : combined;
    }

    private static T? FindNamedElement<T>(DependencyObject node, string name) where T : FrameworkElement
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); ++i)
        {
            var child = VisualTreeHelper.GetChild(node, i);
            if (child is T target && target.Name == name) return target;
            if (FindNamedElement<T>(child, name) is { } nested) return nested;
        }
        return null;
    }
}
