using System.Globalization;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Path = System.Windows.Shapes.Path;

namespace Yaac.WpfPreview.Views;

// The retained native PR control and its optional tail occupy separate shared metadata slots.
public sealed class DockAgentMetadata : Panel
{
    public static readonly DependencyProperty DataProperty = DependencyProperty.Register(
        nameof(Data), typeof(object), typeof(DockAgentMetadata),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure,
            (owner, _) => ((DockAgentMetadata)owner).Rebuild()));

    public object? Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    private PullRequestBadge? pullRequest;
    public PullRequestBadge? PullRequest
    {
        get => pullRequest;
        set
        {
            if (pullRequest is not null)
                Children.Remove(pullRequest);
            pullRequest = value;
            if (value is not null)
                Children.Add(value);
            Rebuild();
        }
    }

    private FrameworkElement?[] parts = [];
    private int[] dropOrder = [];
    private double[] widths = [];
    private int branch = -1;
    private int pr = -1;
    private int prTail = -1;

    private void Rebuild()
    {
        for (int i = Children.Count - 1; i >= 0; i--)
            if (!ReferenceEquals(Children[i], PullRequest))
                Children.RemoveAt(i);

        branch = pr = prTail = -1;
        var items = new List<FrameworkElement?>();
        var priorities = new List<(int Drop, int Index)>();
        if (Data is AgentsData data && data.DockMeta.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in data.DockMeta.EnumerateArray())
            {
                string kind = item.StringField("type");
                FrameworkElement? control = kind switch
                {
                    "provider" => Provider(data),
                    "branch" => WithIcon("branch", item.StringField("name")),
                    "git" => Git(item),
                    "workers" => WithIcon("people", item.Number("count").ToString(CultureInfo.InvariantCulture)),
                    "model" or "target" => Caption(item.StringField("name")),
                    "pr" => PullRequest,
                    _ => null
                };
                if (kind == "prState" && pr >= 0)
                    prTail = items.Count;
                else if (control is null)
                    continue;
                if (kind == "branch")
                    branch = items.Count;
                else if (kind == "pr")
                    pr = items.Count;
                if (item.OptionalNumber("drop") is int drop)
                    priorities.Add((drop, items.Count));
                items.Add(control);
                if (control is not null && !ReferenceEquals(control, PullRequest))
                {
                    control.IsHitTestVisible = false;
                    Children.Add(control);
                }
            }
        }
        parts = items.ToArray();
        widths = new double[parts.Length];
        dropOrder = priorities.OrderBy(part => part.Drop).Select(part => part.Index).ToArray();
    }

    protected override Size MeasureOverride(Size available)
    {
        double gap = DesignResources.Number("space.s");
        double total = 0;
        int shown = 0;
        var measure = new Size(double.PositiveInfinity, available.Height);
        (double number, double tail) = pr < 0 || PullRequest is null ? (0, 0) : PullRequest.MeasureInlineParts(measure);
        for (int i = 0; i < parts.Length; i++)
        {
            if (i == pr)
                widths[i] = number + (prTail < 0 ? tail : 0);
            else if (i == prTail)
                widths[i] = tail;
            else if (parts[i] is { } part)
            {
                part.Measure(measure);
                widths[i] = part.DesiredSize.Width;
            }

            if (widths[i] > 0)
            {
                total += widths[i] + (shown > 0 && i != prTail ? gap : 0);
                shown++;
            }
        }

        foreach (int i in dropOrder)
        {
            if (total <= available.Width)
                break;
            if (widths[i] <= 0)
                continue;
            total -= widths[i] + (shown > 1 && i != prTail ? gap : 0);
            widths[i] = 0;
            shown--;
        }
        if (total > available.Width && branch >= 0 && parts[branch] is { } branchLabel)
        {
            widths[branch] = Math.Max(0, widths[branch] - (total - available.Width));
            branchLabel.Measure(new Size(widths[branch], available.Height));
        }
        bool showTail = prTail < 0 || widths[prTail] > 0;
        PullRequest?.SetInlineTailVisible(showTail);
        return new Size(Math.Max(0, Math.Min(total, available.Width)), DesignResources.Number("type.caption.line"));
    }

    protected override Size ArrangeOverride(Size final)
    {
        double gap = DesignResources.Number("space.s");
        double x = 0;
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] is not { } part)
                continue;
            double desired = widths[i] + (i == pr && prTail >= 0 ? widths[prTail] : 0);
            double width = Math.Clamp(desired, 0, Math.Max(0, final.Width - x));
            part.Arrange(new Rect(x, 0, width, width > 0 ? final.Height : 0));
            if (width > 0)
                x += width + gap;
        }
        return final;
    }

    private static TextBlock Caption(string text, string brush = "YaacMuted")
    {
        var label = new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis, ClipToBounds = true };
        label.SetResourceReference(TextBlock.FontSizeProperty, "Design.type.caption.size");
        label.SetResourceReference(TextBlock.ForegroundProperty, brush);
        return label;
    }

    private static FrameworkElement Provider(AgentsData data)
    {
        if (data.Logo is null)
            return Caption(data.Initial);
        var logo = new Path { Data = data.Logo, Fill = data.LogoColor, Stretch = Stretch.Uniform,
            VerticalAlignment = VerticalAlignment.Center };
        logo.SetResourceReference(WidthProperty, "Design.type.caption.size");
        logo.SetResourceReference(HeightProperty, "Design.type.caption.size");
        return logo;
    }

    private static FrameworkElement WithIcon(string icon, string text)
    {
        var panel = new DockPanel { ClipToBounds = true };
        var glyph = Caption("");
        glyph.SetResourceReference(TextBlock.TextProperty, "Design.icons." + icon);
        glyph.SetResourceReference(TextBlock.FontFamilyProperty, "YaacIconFont");
        glyph.SetResourceReference(MarginProperty, "Design.space.xs.right");
        DockPanel.SetDock(glyph, Dock.Left);
        panel.Children.Add(glyph);
        panel.Children.Add(Caption(text));
        return panel;
    }

    private static FrameworkElement Git(JsonElement item)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, ClipToBounds = true };
        foreach (JsonElement part in item.Array("parts"))
        {
            var label = Caption(part.StringField("text"), part.StringField("kind") switch
            {
                "added" => "YaacGitAdded",
                "modified" => "YaacGitModified",
                "deleted" => "YaacGitDeleted",
                _ => "YaacMuted"
            });
            if (panel.Children.Count > 0)
                label.SetResourceReference(MarginProperty, "Design.space.xs.left");
            panel.Children.Add(label);
        }
        return panel;
    }
}
