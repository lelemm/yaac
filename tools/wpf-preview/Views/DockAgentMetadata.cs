using System.Globalization;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Path = System.Windows.Shapes.Path;

namespace Yaac.WpfPreview.Views;

// The native PR badge remains beside this line with its existing focus and flyouts.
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

    private int[] dropOrder = [];
    private double[] widths = [];
    private int branch = -1;

    private void Rebuild()
    {
        Children.Clear();
        branch = -1;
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
                    _ => null
                };
                if (control is null)
                    continue;
                if (kind == "branch")
                    branch = Children.Count;
                if (item.OptionalNumber("drop") is int drop)
                    priorities.Add((drop, Children.Count));
                Children.Add(control);
            }
        }
        widths = new double[Children.Count];
        dropOrder = priorities.OrderBy(part => part.Drop).Select(part => part.Index).ToArray();
    }

    protected override Size MeasureOverride(Size available)
    {
        double gap = DesignResources.Number("space.s");
        double total = -gap;
        for (int i = 0; i < Children.Count; i++)
        {
            Children[i].Measure(new Size(double.PositiveInfinity, available.Height));
            widths[i] = Children[i].DesiredSize.Width;
            total += widths[i] + gap;
        }

        foreach (int i in dropOrder)
        {
            if (total <= available.Width)
                break;
            total -= widths[i] + gap;
            widths[i] = 0;
        }
        if (total > available.Width && branch >= 0)
        {
            widths[branch] = Math.Max(0, widths[branch] - (total - available.Width));
            Children[branch].Measure(new Size(widths[branch], available.Height));
        }
        double height = DesignResources.Number("type.caption.line");
        return new Size(Math.Max(0, Math.Min(total, available.Width)), height);
    }

    protected override Size ArrangeOverride(Size final)
    {
        double gap = DesignResources.Number("space.s");
        double x = 0;
        for (int i = 0; i < Children.Count; i++)
        {
            double width = Math.Clamp(widths[i], 0, Math.Max(0, final.Width - x));
            Children[i].Arrange(new Rect(x, 0, width, width > 0 ? final.Height : 0));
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
