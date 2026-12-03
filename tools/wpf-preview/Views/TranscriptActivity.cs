using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace Yaac.WpfPreview.Views;

internal sealed class TranscriptActivity : StackPanel
{
    private readonly DockPanel line = new() { MinHeight = 28, ClipToBounds = true, LastChildFill = false };
    internal FrameworkElement LineHitArea => linePlate;
    private readonly ActivityDisclosure linePlate = new() { Background = Brushes.Transparent };
    private readonly DockPanel expandedArea = new();
    private readonly StackPanel expanded = new();
    private readonly WrapPanel peers = new();
    private readonly TextBlock receipt = Label("");
    private readonly TextBlock resultLabel = Label("Result");
    private readonly TextBlock groupError = new()
    {
        Foreground = TranscriptColors.Error, TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(22, 1, 8, 6), FontSize = 12,
    };
    private readonly TranscriptText message;
    private readonly TranscriptText result;
    private readonly TranscriptRowState state;
    private readonly Action<JsonElement> open;
    private readonly Button disclosure;
    private readonly Button rest;
    private readonly IconGlyph staticMark = new();
    private readonly RunningSpinner spinner = new();
    private readonly bool call;
    private readonly Action showDetails;
    private JsonElement current;
    private bool canExpand;
    private Run? workedHint;
    private JsonElement groupToggle;
    private bool groupOpen;
    private string mark = "";

    public TranscriptActivity(TranscriptRowState state, Action<JsonElement> open,
        FrameworkElement details, Action showDetails, bool call)
    {
        this.state = state;
        this.call = call;
        this.open = open;
        this.showDetails = showDetails;
        spinner.SetResourceReference(RunningSpinner.DrawingSizeProperty, "Design.mark.row");
        double inset = InteractionSurface.Metric("space.s");
        expandedArea.Margin = new Thickness(inset, InteractionSurface.Metric("space.xs"), inset, inset);
        linePlate.ToggleRequested += Toggle;
        linePlate.MinHeight = InteractionSurface.Metric("row.activity");
        linePlate.Padding = new Thickness(8, 0, 8, 0);
        linePlate.Child = line;
        linePlate.KeyDown += (_, e) =>
        {
            if (e.OriginalSource == linePlate && e.Key is Key.Enter or Key.Space && canExpand)
            {
                Toggle();
                e.Handled = true;
            }
        };
        Children.Add(linePlate);
        Children.Add(groupError);
        Children.Add(expandedArea);
        line.Background = Brushes.Transparent;
        linePlate.MouseEnter += (_, _) => UpdateMark();
        linePlate.MouseLeave += (_, _) => UpdateMark();
        linePlate.IsKeyboardFocusWithinChanged += (_, _) => UpdateMark();
        Loaded += (_, _) => UpdateMark();
        linePlate.MouseLeftButtonUp += (_, _) => Toggle();
        disclosure = new Button
        {
            Style = (Style)FindResource("YaacQuietButton"), Padding = new Thickness(0),
            FontSize = InteractionSurface.Metric("type.caption.size"), Margin = new Thickness(6, 0, 0, 0),
        };
        disclosure.Click += (_, _) => Toggle();
        disclosure.IsKeyboardFocusWithinChanged += (_, _) => UpdateMark();
        staticMark.Width = 24;
        staticMark.Margin = new Thickness(0);
        staticMark.TextAlignment = TextAlignment.Center;

        var rule = new Border
        {
            Width = 1, Margin = new Thickness(0, 1, 0, 2),
            Background = TranscriptColors.Rule, HorizontalAlignment = HorizontalAlignment.Center,
        };
        var guide = new Border
        {
            Width = 24, Margin = new Thickness(0), Background = Brushes.Transparent,
            Child = rule, Cursor = Cursors.Hand, ToolTip = "Collapse",
        };
        guide.MouseEnter += (_, _) => rule.Background = TranscriptColors.Muted;
        guide.MouseLeave += (_, _) => rule.Background = TranscriptColors.Rule;
        guide.MouseLeftButtonUp += (_, _) => Toggle();
        expandedArea.Children.Add(guide);
        expandedArea.Children.Add(expanded);
        expanded.Children.Add(peers);
        message = new TranscriptText("call-message", state) { Foreground = TranscriptColors.Text };
        result = new TranscriptText("call-result", state) { Foreground = TranscriptColors.Text };
        message.SetTypography("ui");
        result.SetTypography("ui");
        SetBodyRole(receipt, "caption");
        SetBodyRole(resultLabel, "caption");
        resultLabel.FontWeight = FontWeights.Bold;
        expanded.Children.Add(message);
        expanded.Children.Add(receipt);
        expanded.Children.Add(resultLabel);
        expanded.Children.Add(result);
        expanded.Children.Add(details);
        rest = new Button
        {
            Style = (Style)FindResource("YaacQuietButton"),
            HorizontalAlignment = HorizontalAlignment.Left,
            Foreground = TranscriptColors.Link,
            FontSize = 12,
            Visibility = Visibility.Collapsed,
        };
        rest.Click += (_, _) => open(current.Value("restAction"));
        expanded.Children.Add(rest);
        expandedArea.Visibility = Visibility.Collapsed;
    }

    public void Render(JsonElement data)
    {
        current = data;
        mark = data.Value("mark").Text();
        var markerTone = TranscriptColors.Tone(data.Value("tone").Text(), TranscriptColors.Muted);
        var tone = mark == "×" ? TranscriptColors.Muted : markerTone;
        var pills = data.Value("pills").Elements().ToArray();
        groupToggle = data.Value("groupToggle");
        groupOpen = data.Value("groupOpen").Flag();
        groupError.Text = data.Value("groupError").Text();
        groupError.Visibility = groupError.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        canExpand = groupToggle.Value("enabled").Flag() || data.Value("activityToggle").Value("enabled").Flag()
            || pills.Length > 0 || data.Value("parts").Elements().Any(part =>
                part.Value("kind").Text() == "image" || part.Value("text").OptionalText() is not null)
            || new[] { "detail", "message", "result", "receipt" }.Any(field => data.Value(field).OptionalText() is not null);
        if (data.TryGetProperty("expandable", out var expandable)) canExpand = expandable.Flag();
        disclosure.Foreground = markerTone;
        staticMark.Foreground = markerTone;
        staticMark.Symbol = mark switch
        {
            "×" => "failed", "↗" => "mesh-out", "↙" => "mesh-in", "↔" => "mesh-both",
            "✓" => "done", "↻" => "refresh", "⑂" => "fork", "⌛" => "waiting",
            "▪" => "stop", "ⓘ" => "info", _ => "",
        };
        line.Cursor = canExpand ? Cursors.Hand : null;
        if (disclosure.Parent is OptionalMetadata oldInline) oldInline.Children.Clear();
        line.Children.Clear();
        var kind = data.Value("kind").Text();
        bool worked = kind == "worked";
        bool step = data.Value("step").Flag() || data.Value("foldRun").OptionalText() != null;
        if (step || staticMark.Symbol.Length > 0) line.Children.Add(staticMark);
        var compact = data.Value("compactLine");
        bool oneLine = compact.ValueKind == JsonValueKind.Object;
        if (oneLine)
        {
            if (staticMark.Parent == line) line.Children.Remove(staticMark);
            staticMark.Symbol = compact.Value("glyph").Text();
            if (staticMark.Symbol == "spinner")
            {
                spinner.Width = spinner.Height = InteractionSurface.Metric("row.icon");
                spinner.Margin = new Thickness(0, 0, InteractionSurface.Metric("row.gap"), 0);
                spinner.Foreground = TranscriptColors.Text;
                line.Children.Add(spinner);
            }
            else line.Children.Add(staticMark);
            tone = TranscriptColors.Muted;
        }
        var tail = oneLine ? null : data.Value("tail").OptionalText();
        if (tail is not null)
        {
            var status = Label($"· {tail}", tone);
            status.MaxWidth = 210;
            status.ToolTip = tail;
            DockPanel.SetDock(status, Dock.Right);
            line.Children.Add(status);
        }
        workedHint = null;
        string lead = oneLine ? compact.Value("text").Text() : data.Value("lead").Text();
        if (worked && data.Value("stepsLabel").OptionalText() is { } steps) lead += " · " + steps;
        bool inlineDisclosure = canExpand && !worked && (oneLine ||
            (pills.Length == 0 && !call && data.Value("after").OptionalText() == null));
        if (inlineDisclosure)
        {
            var labels = new OptionalMetadata { TrimIndex = 0, Gap = InteractionSurface.Metric("space.m"), ClipToBounds = true };
            var title = Label(lead, tone);
            if (oneLine && compact.Value("name").OptionalText() is { } name)
            {
                title.Inlines.Clear();
                title.Inlines.Add(new Run(compact.Value("before").Text()));
                title.Inlines.Add(PeerLink(name, compact.Value("action"), open));
                title.Inlines.Add(new Run(compact.Value("after").Text()));
            }
            title.Name = "Title";
            title.Margin = new Thickness();
            title.ToolTip = lead;
            labels.Children.Add(title);
            var counts = new OptionalMetadata { Gap = InteractionSurface.Metric("space.xs") };
            AddLabel(counts, data.Value("added").Text(), TranscriptColors.Success);
            AddLabel(counts, data.Value("removed").Text(), TranscriptColors.Error);
            disclosure.Margin = new Thickness();
            if (counts.Children.Count > 0)
            {
                labels.Gap = InteractionSurface.Metric("space.s");
                foreach (TextBlock count in counts.Children)
                {
                    count.Margin = new Thickness(0);
                    count.SetResourceReference(TextBlock.FontSizeProperty, "Design.type.caption.size");
                }
                labels.Children.Add(counts);
                disclosure.Margin = new Thickness(InteractionSurface.Metric("space.xs"), 0, 0, 0);
            }
            labels.Children.Add(disclosure);
            line.Children.Add(labels);
        }
        else
        {
            disclosure.Margin = new Thickness(6, 0, 0, 0);
            var resting = data.Value("leadAtRest").OptionalText();
            if (worked)
            {
                var label = Label(lead, tone);
                label.Name = "WorkedTitle";
                if (resting != null && resting.Length < lead.Length && lead.StartsWith(resting, StringComparison.Ordinal))
                {
                    label.Inlines.Clear();
                    label.Inlines.Add(resting);
                    workedHint = new Run(lead[resting.Length..]);
                    label.Inlines.Add(workedHint);
                }
                line.Children.Add(label);
            }
            else AddLabel(line, lead, tone);
        }
        if (!oneLine)
        {
            foreach (var pill in pills.Take(3))
                line.Children.Add(Pill(pill));
            if (pills.Length > 3)
                AddLabel(line, $"+{pills.Length - 3}", tone);
            AddLabel(line, data.Value("after").Text(), tone);
            var preview = data.Value("preview").OptionalText();
            if (call)
                line.Children.Add(Label(preview is null ? "" : $"“{preview}”", tone));
            else if (!inlineDisclosure && (data.Value("added").OptionalText() != null || data.Value("removed").OptionalText() != null))
            {
                // The last child gets the remaining width, so long titles elide before the counts.
                var counts = new StackPanel { Orientation = Orientation.Horizontal };
                AddLabel(counts, data.Value("added").Text(), TranscriptColors.Success);
                AddLabel(counts, data.Value("removed").Text(), TranscriptColors.Error);
                DockPanel.SetDock(counts, Dock.Right);
                line.Children.Add(counts);
            }
        }

        bool textToggle = worked && (data.Value("workedLabel").Flag() || data.Value("stepsLabel").OptionalText() != null);
        linePlate.Focusable = canExpand;
        disclosure.Focusable = false;
        if (linePlate.Focusable) AutomationProperties.SetName(linePlate, lead);
        if (canExpand && !textToggle && !inlineDisclosure) line.Children.Add(disclosure);
        if (groupToggle.Value("enabled").Flag())
        {
            expandedArea.Visibility = Visibility.Collapsed;
            UpdateDisclosure(groupOpen);
            return;
        }
        var isOpen = data.Value("activityOpen").Flag(state.Expanded.GetValueOrDefault("activity", data.Value("defaultExpanded").Flag()));
        ShowExpanded(canExpand && isOpen);
        if (IsExpanded)
            RenderDetails(data);
    }

    private void RenderDetails(JsonElement data)
    {
        var tone = TranscriptColors.Tone(data.Value("tone").Text(), TranscriptColors.Muted);
        var pills = data.Value("pills").Elements().ToArray();
        peers.Children.Clear();
        var compact = data.Value("compactLine");
        if (compact.ValueKind == JsonValueKind.Object)
        {
            peers.Orientation = Orientation.Vertical;
            var lines = compact.Value("body").Elements().Select(x => x.Text()).ToArray();
            for (int i = 0; i < Math.Max(lines.Length, pills.Length); i++)
            {
                var peer = i < pills.Length ? pills[i] : default;
                var name = peer.Value("label").Text();
                var text = i < lines.Length ? lines[i] : name;
                var label = Label(text, TranscriptColors.Text);
                SetBodyRole(label, "ui");
                label.TextWrapping = TextWrapping.Wrap;
                if (name.Length > 0 && text.StartsWith(name, StringComparison.Ordinal))
                {
                    label.Inlines.Clear();
                    if (i == 0 && data.Value("heading").OptionalText() is { } heading)
                        label.Inlines.Add(new Run(heading + " ") { Foreground = TranscriptColors.Muted });
                    label.Inlines.Add(PeerLink(name, peer, open));
                    label.Inlines.Add(new Run(text[name.Length..]));
                    if (lines.Length == 0)
                    {
                        var metadata = new[] { peer.Value("provider").OptionalText(), peer.Value("machine").OptionalText() };
                        foreach (var value in metadata.OfType<string>())
                            label.Inlines.Add(new Run(" · " + value) { Foreground = TranscriptColors.Muted });
                    }
                }
                peers.Children.Add(label);
                if (peer.Value("detail").OptionalText() is { } detail)
                {
                    var metadata = Label(detail, TranscriptColors.Muted);
                    SetBodyRole(metadata, "caption");
                    peers.Children.Add(metadata);
                }
            }
        }
        else if (pills.Length > 0)
        {
            peers.Orientation = Orientation.Horizontal;
            AddLabel(peers, data.Value("heading").Text(), tone);
            foreach (var pill in pills)
            {
                peers.Children.Add(Pill(pill));
                if (pill.Value("detail").OptionalText() is { } detail)
                    AddLabel(peers, detail, tone);
            }
        }
        message.Show(data.Value("message").Text(), "markdown", data.Value("messageBlocks"));
        receipt.Text = data.Value("receipt").OptionalText() ?? compact.Value("receipt").Text();
        receipt.Foreground = tone;
        receipt.Visibility = receipt.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        var resultText = data.Value("result").Text();
        resultLabel.Visibility = resultText.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        result.Show(resultText, "markdown", data.Value("resultBlocks"));
        var action = data.Value("restAction");
        var reveal = action.Value("enabled").Flag();
        if (!reveal && rest.IsKeyboardFocusWithin)
            disclosure.Focus();
        rest.Content = action.Value("label").Text();
        rest.Visibility = reveal ? Visibility.Visible : Visibility.Collapsed;
    }

    public void DetachDetails(FrameworkElement details) => expanded.Children.Remove(details);

    public bool IsExpanded => expandedArea.Visibility == Visibility.Visible;

    private void Toggle()
    {
        if (!canExpand) return;
        if (groupToggle.Value("enabled").Flag())
        {
            open(groupToggle);
            return;
        }
        var action = current.Value("activityToggle");
        if (action.Value("enabled").Flag())
        {
            open(action);
            return;
        }
        var nextOpen = !IsExpanded;
        state.Expanded["activity"] = nextOpen;
        ShowExpanded(nextOpen);
        if (IsExpanded)
        {
            RenderDetails(current);
            showDetails();
        }
    }

    private void ShowExpanded(bool value)
    {
        expandedArea.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
        UpdateDisclosure(value);
    }

    private void UpdateDisclosure(bool value)
    {
        linePlate.SetExpanded(value);
        var verb = value ? "Collapse" : "Expand";
        var subject = current.Value("disclosureName").OptionalText() ?? (call ? "agent call" : "tool details");
        var name = $"{verb} {subject}";
        AutomationProperties.SetName(disclosure, name);
        disclosure.ToolTip = name;
        UpdateMark();
    }

    internal void PoseForCapture(string state)
    {
        InteractionSurface.SetPose(linePlate, state);
        UpdateMark();
    }

    private void UpdateMark()
    {
        bool opened = groupToggle.Value("enabled").Flag() ? groupOpen : IsExpanded;
        linePlate.Selected = current.Value("highlighted").Flag();
        line.Background = Brushes.Transparent;
        var holds = current.Value("holds").OptionalText() ?? current.Value("disclosureName").Text() switch
        {
            "thought" => "reasoning", "file diff" => "diff", _ => "Details",
        };
        bool worked = current.Value("kind").Text() == "worked";
        disclosure.Content = worked && current.Value("stepsLabel").OptionalText() is { } steps
            ? "· " + steps : current.Value("stepLabel").OptionalText() ?? (opened ? (current.Value("hide").OptionalText() ?? "Hide") : holds);
        var pose = InteractionSurface.GetPose(linePlate)?.Split('+');
        bool active = pose is null ? linePlate.IsMouseOver || linePlate.IsKeyboardFocusWithin :
            pose.Contains("hover") || pose.Contains("focus") || pose.Contains("pressed");
        if (workedHint != null)
            workedHint.Foreground = active ? TranscriptColors.Muted : Brushes.Transparent;
        bool generic = !worked && !opened && (current.TryGetProperty("stepLabelAtRest", out var resting)
            ? resting.ValueKind == JsonValueKind.Null : holds == "Details");
        disclosure.Opacity = generic && !active ? 0 : 1;
        disclosure.Foreground = active ? TranscriptColors.Text : TranscriptColors.Muted;
        if (linePlate.Focusable)
            AutomationProperties.SetHelpText(linePlate, opened ? "Hide details" : $"Show {holds}");

    }

    internal static Inline PeerLink(string name, JsonElement action, Action<JsonElement> open)
    {
        if (!action.Value("enabled").Flag()) return new Run(name);
        var link = new Hyperlink(new Run(name)) { Style = (Style)Application.Current.FindResource("YaacInlineLink") };
        link.Click += (_, e) => { open(action); e.Handled = true; };
        AutomationProperties.SetName(link, name);
        return link;
    }

    private FrameworkElement Pill(JsonElement data)
    {
        var title = data.Value("label").Text();
        var target = data.Value("machine").OptionalText();
        var clickable = data.Value("enabled").Flag();
        var text = Label(target is null ? title : $"{title} · {target}",
            clickable ? TranscriptColors.Text : TranscriptColors.Muted);
        text.Margin = new Thickness(0);
        text.MaxWidth = 185;
        var face = new DockPanel();
        if (AgentsRow.ReadLogo(data.Value("logo").Text()) is { } logo)
        {
            face.Children.Add(new System.Windows.Shapes.Path
            {
                Data = logo, Fill = TranscriptColors.Muted, Stretch = Stretch.Uniform,
                Width = 12, Height = 12, Margin = new Thickness(0, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center,
            });
        }
        face.Children.Add(text);
        var plate = new Border
        {
            Child = face, Background = Palette.Brush("YaacInput"), CornerRadius = new CornerRadius(10),
            Padding = new Thickness(7, 1, 7, 1), VerticalAlignment = VerticalAlignment.Center,
        };
        if (!clickable)
        {
            plate.Margin = new Thickness(0, 0, 5, 0);
            return plate;
        }
        var button = new Button
        {
            Style = (Style)FindResource("YaacQuietButton"), Content = plate, Padding = new Thickness(0),
            MinHeight = 0, Margin = new Thickness(0, 0, 5, 0), ToolTip = text.Text,
        };
        AutomationProperties.SetName(button, title);
        button.Click += (_, _) => open(data);
        return button;
    }

    private static void AddLabel(Panel panel, string text, Brush tone)
    {
        if (text.Length > 0) panel.Children.Add(Label(text, tone));
    }

    private static void SetBodyRole(TextBlock label, string role)
    {
        label.SetResourceReference(TextBlock.FontSizeProperty, $"Design.type.{role}.size");
        label.SetResourceReference(TextBlock.LineHeightProperty, $"Design.type.{role}.line");
        label.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        label.Margin = new Thickness(0);
    }

    private static TextBlock Label(string text, Brush? tone = null) => new()
    {
        Text = text, Foreground = tone ?? TranscriptColors.Muted, TextTrimming = TextTrimming.CharacterEllipsis,
        Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center, FontSize = InteractionSurface.Metric("type.ui.size"),
    };
}
