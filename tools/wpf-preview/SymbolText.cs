using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;

namespace Yaac.WpfPreview;

internal static class SymbolText
{
    internal static string? IconName(char character) => character switch
    {
        '←' => "back",
        '→' => "forward",
        '↑' => "ahead",
        '↓' => "behind",
        '⇄' => "mesh-both",
        '⋯' => "more",
        _ => null,
    };

    internal static bool HasSymbols(string text) => text.Any(character => IconName(character) is not null);

    internal static TextBlock Label(string text)
    {
        var block = new TextBlock();
        if (!HasSymbols(text))
        {
            block.Text = text;
            return block;
        }

        AutomationProperties.SetName(block, text);
        int start = 0;
        for (int i = 0; i < text.Length; i++)
        {
            if (IconName(text[i]) is not { } symbol) continue;
            if (i > start) block.Inlines.Add(new Run(text[start..i]));
            var icon = new Run { FontWeight = FontWeights.Normal };
            icon.SetResourceReference(TextElement.FontFamilyProperty, YaacFonts.IconResource);
            icon.SetResourceReference(Run.TextProperty, "Design.icons." + symbol);
            block.Inlines.Add(icon);
            if (i + 1 < text.Length && char.IsDigit(text[i + 1]))
            {
                var gap = new Border { Height = 1 };
                gap.SetResourceReference(FrameworkElement.WidthProperty, "Design.space.hair");
                block.Inlines.Add(new InlineUIContainer(gap));
            }
            start = i + 1;
        }
        if (start < text.Length) block.Inlines.Add(new Run(text[start..]));
        return block;
    }

    internal static void SetMenuHeader(MenuItem item, string label)
    {
        if (!HasSymbols(label))
        {
            item.Header = label.Replace("_", "__");
            item.ClearValue(AutomationProperties.NameProperty);
            return;
        }

        if (item.Header is TextBlock block && AutomationProperties.GetName(block) == label) return;
        item.Header = Label(label);
        AutomationProperties.SetName(item, label);
    }

    internal static TextBlock MenuHeading(string text)
    {
        var label = Label(text);
        var height = InteractionSurface.Metric("menu.header");
        var line = InteractionSurface.Metric("type.caption.line");
        var pad = InteractionSurface.Metric("row.padX");
        label.SetResourceReference(TextBlock.FontSizeProperty, "Design.type.caption.size");
        label.SetResourceReference(TextBlock.ForegroundProperty, "YaacMuted");
        var inset = (height - line) / 2;
        label.Margin = new Thickness(pad, inset, pad, inset);
        label.MinHeight = line;
        label.LineHeight = line;
        label.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        return label;
    }
}
