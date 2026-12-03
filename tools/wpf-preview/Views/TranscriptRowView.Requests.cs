using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;

namespace Yaac.WpfPreview.Views;

public sealed partial class TranscriptRowView
{
    private readonly IconGlyph requestGlyph = new();
    private readonly DockPanel approvalWarning = new();
    private readonly TextBlock warningText = Label();
    private readonly DockPanel approvalMeta = new();
    private readonly StackPanel approvalExplanation = new();
    private readonly TextBlock explanationTitle = Caption("");
    private readonly TextBlock explanationText = Label(color: TranscriptColors.Text);
    private string? requestId;

    private void RefreshRequestChrome(JsonElement data, string kind)
    {
        requestId = data.Value("requestId").OptionalText() ?? data.Value("requestLocation").Value("requestId").OptionalText();
        AutomationProperties.SetAutomationId(plate, requestId is null ? "" : $"live.transcript.card.{requestId}");
        AutomationProperties.SetName(plate, requestId is null ? "" : data.Value("title").Text());
        AutomationProperties.SetAutomationId(title, requestId is null ? "" : $"live.transcript.card.{requestId}.title");
        title.HorizontalAlignment = requestId is null ? HorizontalAlignment.Stretch : HorizontalAlignment.Left;

        title.SetResourceReference(TextBlock.FontSizeProperty, "Design.type.rowTitle.size");
        title.SetResourceReference(TextBlock.LineHeightProperty, "Design.type.rowTitle.line");
        title.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        title.FontWeight = FontWeights.Bold;

        requestGlyph.Symbol = kind switch
        {
            "approval" => "terminal",
            "question" => "question",
            "permission" => "lock",
            "form" or "dialog" => "file",
            "request" => "info",
            _ => "",
        };
        requestGlyph.Visibility = requestGlyph.Symbol.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        requestGlyph.SetResourceReference(WidthProperty, "Design.row.slot");
        requestGlyph.Margin = new Thickness(0, 0, InteractionSurface.Metric("row.gap"), 0);
        requestGlyph.Foreground = TranscriptColors.Muted;
        status.SetResourceReference(TextBlock.FontSizeProperty, "Design.type.caption.size");
        status.SetResourceReference(TextBlock.LineHeightProperty, "Design.type.caption.line");
        status.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        status.Margin = new Thickness(0, card ? InteractionSurface.Metric("space.s") : 0, 0, 0);

        if (kind != "approval")
            return;
        var warning = data.Value("approvalWarning").Text();
        approvalWarning.Visibility = warning.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        if (approvalWarning.Children.Count == 0)
        {
            var icon = new IconGlyph { Symbol = "warning", Foreground = TranscriptColors.Warning };
            icon.SetResourceReference(TextBlock.FontSizeProperty, "Design.type.caption.size");
            icon.SetResourceReference(WidthProperty, "Design.row.slot");
            icon.Margin = new Thickness(0, 0, InteractionSurface.Metric("space.xs"), 0);
            approvalWarning.Children.Add(icon);
            approvalWarning.Children.Add(warningText);
            warningText.SetResourceReference(TextBlock.FontSizeProperty, "Design.type.caption.size");
            warningText.SetResourceReference(TextBlock.LineHeightProperty, "Design.type.caption.line");
            warningText.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            approvalWarning.SetResourceReference(MarginProperty, "Design.space.xs.top");
        }
        SetLabel(warningText, warning, TranscriptColors.Text);
        if (!Same("approvalMeta", data))
            UpdateApprovalMeta(data.Value("approvalMeta"));
        var explanation = data.Value("approvalExplanation");
        approvalExplanation.Visibility = explanation.ValueKind == JsonValueKind.Object
            ? Visibility.Visible : Visibility.Collapsed;
        if (approvalExplanation.Children.Count == 0)
        {
            approvalExplanation.SetResourceReference(MarginProperty, "Design.space.xs.top");
            explanationText.SetResourceReference(TextBlock.FontSizeProperty, "Design.type.ui.size");
            explanationText.SetResourceReference(TextBlock.LineHeightProperty, "Design.type.ui.line");
            explanationText.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            approvalExplanation.Children.Add(explanationTitle);
            approvalExplanation.Children.Add(explanationText);
        }
        SetLabel(explanationTitle, explanation.Value("label").Text());
        SetLabel(explanationText, explanation.Value("text").Text());
    }

    internal bool PoseApprovalFocusForCapture()
    {
        var firstDecision = buttons.FirstOrDefault(entry => entry.Key.StartsWith("approval:", StringComparison.Ordinal)
            && entry.Value.IsEnabled).Value;
        if (firstDecision is null)
            return false;
        InteractionSurface.SetPose(firstDecision, "focus");
        return true;
    }

    private void UpdateApprovalMeta(JsonElement meta)
    {
        approvalMeta.Children.Clear();
        var cwd = meta.Value("cwd").OptionalText();
        var agent = meta.Value("startedByAgent").Flag();
        approvalMeta.Visibility = cwd is not null || agent ? Visibility.Visible : Visibility.Collapsed;
        approvalMeta.SetResourceReference(MarginProperty, "Design.space.s.top");
        if (cwd is not null)
        {
            var folder = new IconGlyph { Symbol = "folder", Foreground = TranscriptColors.Muted };
            folder.SetResourceReference(TextBlock.FontSizeProperty, "Design.type.caption.size");
            folder.SetResourceReference(WidthProperty, "Design.type.caption.line");
            folder.Margin = new Thickness(0, 0, InteractionSurface.Metric("space.xs"), 0);
            approvalMeta.Children.Add(folder);
        }

        var text = cwd ?? "";
        if (agent) text += cwd is null ? "Started by an agent, not by you" : " · Started by an agent, not by you";
        var line = Caption(text);
        line.TextWrapping = TextWrapping.NoWrap;
        line.TextTrimming = TextTrimming.CharacterEllipsis;
        line.ToolTip = cwd is null ? text : $"Working directory · {text}";
        AutomationProperties.SetName(line, (string)line.ToolTip);
        approvalMeta.Children.Add(line);
    }

    private void UpdateRequestOrigin(JsonElement origin)
    {
        taskHeader.Children.Clear();
        taskHeader.SetResourceReference(MarginProperty, "Design.space.xs.bottom");
        if (origin.Value("title").OptionalText() is { } source)
        {
            taskHeader.Children.Add(Caption("From"));
            var name = ActionButton(origin, source, includeDraft: false);
            StyleOriginLink(name, bold: true);
            // Both labels open the same worker, with the automation id on the explicit action.
            AutomationProperties.SetAutomationId(name, "");
            taskHeader.Children.Add(name);
            taskHeader.Children.Add(Caption($"· {origin.Value("detail").Text()}"));
        }
        else
            taskHeader.Children.Add(Caption(origin.Value("heading").Text()));
        var open = ActionButton(origin, includeDraft: false);
        StyleOriginLink(open);
        taskHeader.Children.Add(open);
    }

    private static TextBlock Caption(string value)
    {
        var label = Label(value, color: TranscriptColors.Muted);
        label.SetResourceReference(TextBlock.FontSizeProperty, "Design.type.caption.size");
        label.SetResourceReference(TextBlock.LineHeightProperty, "Design.type.caption.line");
        label.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        label.VerticalAlignment = VerticalAlignment.Center;
        return label;
    }

    private void StyleOriginLink(Button button, bool bold = false)
    {
        button.Style = (Style)FindResource(bold ? "YaacLinkButton" : "YaacQuietButton");
        button.FontWeight = bold ? FontWeights.Bold : FontWeights.Normal;
        button.SetResourceReference(Control.FontSizeProperty, "Design.type.caption.size");
        button.SetResourceReference(MinHeightProperty, "Design.control.heightSmall");
        button.SetResourceReference(PaddingProperty, bold ? "Design.space.xs.horizontal" : "Design.control.padXSmall.horizontal");
        button.Margin = new Thickness(0);
    }

    private void StyleRequestAction(Button button, JsonElement descriptor, string caption, bool primary)
    {
        var id = descriptor.Value("id").Text();
        var reason = descriptor.Value("detail").OptionalText();
        var key = descriptor.Value("key").Text();
        if (key == "Escape") key = "Esc";
        var helper = descriptor.Value("placement").Text() == "helper";
        if (helper)
        {
            button.Style = (Style)FindResource("YaacQuietButton");
            button.SetResourceReference(Control.FontSizeProperty, "Design.type.caption.size");
        }
        var face = IconGlyph.ButtonFace(caption, key, primary);
        // A long provider-supplied decision remains readable even when it fills its own row.
        var label = (TextBlock)face.Children[0];
        label.TextWrapping = TextWrapping.Wrap;
        var wrappingFace = new DockPanel();
        if (face.Children.Count > 1)
        {
            var hint = face.Children[1];
            face.Children.Remove(hint);
            DockPanel.SetDock(hint, Dock.Right);
            wrappingFace.Children.Add(hint);
        }
        face.Children.Remove(label);
        wrappingFace.Children.Add(label);
        button.Content = wrappingFace;
        button.FontWeight = primary ? FontWeights.Bold : FontWeights.Normal;
        if (helper)
        {
            button.SetResourceReference(PaddingProperty, "Design.control.padXSmall.horizontal");
            button.Margin = new Thickness(0);
            button.SetResourceReference(MinHeightProperty, "Design.control.heightSmall");
        }
        else
        {
            button.SetResourceReference(PaddingProperty, "Design.control.padX.horizontal");
            button.SetResourceReference(MinHeightProperty, "Design.control.height");
            button.Margin = new Thickness(0, 0, InteractionSurface.Metric("space.xs"), 0);
        }
        AutomationProperties.SetName(button, caption);
        IdentifyRequestAction(button, id, reason);
        if (reason is not null)
            ToolTipService.SetShowsToolTipOnKeyboardFocus(button, true);
    }

    private void IdentifyRequestAction(DependencyObject element, string id, string? reason = null)
    {
        if (requestId is null)
            return;
        AutomationProperties.SetAutomationId(element, $"live.transcript.card.{requestId}.{id}");
        if (reason is not null)
            AutomationProperties.SetHelpText(element, reason);
    }

    private sealed class TranscriptPlate : Border
    {
        private Brush? accent;

        public TranscriptPlate() => SetResourceReference(CornerRadiusProperty, "Design.radius.card.corners");

        public void SetAccent(Brush? brush)
        {
            if (ReferenceEquals(accent, brush)) return;
            accent = brush;
            InvalidateVisual();
        }

        protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);

        protected override void OnRender(DrawingContext context)
        {
            base.OnRender(context);
            if (accent is null || ActualWidth == 0 || ActualHeight == 0) return;
            var radius = CornerRadius.TopLeft;
            context.PushClip(new RectangleGeometry(new Rect(RenderSize), radius, radius));
            context.DrawRectangle(accent, null, new Rect(0, 0, InteractionSurface.Metric("line.accent"), ActualHeight));
            context.Pop();
        }
    }

    private sealed class CardActions : Panel
    {
        internal Button? Helper { get; set; }

        protected override Size MeasureOverride(Size available)
        {
            foreach (UIElement child in InternalChildren)
                child.Measure(available);
            return Layout(available.Width, arrange: false);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            Layout(finalSize.Width, arrange: true);
            return finalSize;
        }

        private Size Layout(double width, bool arrange)
        {
            double x = 0, y = 0, height = 0, usedWidth = 0;
            var placements = arrange ? new List<(UIElement Child, double X)>() : null;
            foreach (UIElement child in InternalChildren)
            {
                var size = child.DesiredSize;
                if (x > 0 && x + size.Width > width)
                    FinishLine();
                if (ReferenceEquals(child, Helper) && double.IsFinite(width))
                    x = Math.Max(x, width - size.Width);
                placements?.Add((child, x));
                x += size.Width;
                usedWidth = Math.Max(usedWidth, x);
                height = Math.Max(height, size.Height);
            }
            FinishLine();
            return new Size(usedWidth, y);

            void FinishLine()
            {
                if (placements is not null)
                {
                    foreach (var (child, left) in placements)
                    {
                        var desired = child.DesiredSize;
                        child.Arrange(new Rect(new Point(left, y + (height - desired.Height) / 2), desired));
                    }
                    placements.Clear();
                }
                x = 0;
                y += height;
                height = 0;
            }
        }
    }
}
