using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Yaac.WpfPreview;

/// A symbol in the bundled face, independent of the user's UI and code font preferences.
public sealed class IconGlyph : TextBlock
{
    public static readonly DependencyProperty SymbolProperty = DependencyProperty.Register(
        nameof(Symbol), typeof(string), typeof(IconGlyph), new PropertyMetadata("", (d, e) =>
        {
            var glyph = (IconGlyph)d;
            if (e.NewValue is string { Length: > 0 } name)
                glyph.SetResourceReference(TextProperty, "Design.icons." + name);
            else glyph.ClearValue(TextProperty);
        }));

    public string Symbol { get => (string)GetValue(SymbolProperty); set => SetValue(SymbolProperty, value); }

    public IconGlyph()
    {
        SetResourceReference(FontFamilyProperty, YaacFonts.IconResource);
        SetResourceReference(FontSizeProperty, "Design.row.icon");
        FontWeight = FontWeights.Normal;
        TextAlignment = TextAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;
        IsHitTestVisible = false;
    }

    // DirectWrite's 16-unit Codicon baseline sits one physical pixel above the shared
    // face in the 1x state sheet. Keep its layout slot and its 12-unit baseline intact.
    private static readonly TranslateTransform FullSizeBaseline = new(0, 1);
    static IconGlyph()
    {
        FontSizeProperty.OverrideMetadata(typeof(IconGlyph), new FrameworkPropertyMetadata((d, e) =>
        {
            var glyph = (IconGlyph)d;
            if (Application.Current?.TryFindResource("Design.row.icon") is double fullSize)
                glyph.RenderTransform = (double)e.NewValue == fullSize ? FullSizeBaseline : Transform.Identity;
        }));
    }

    internal static StackPanel ButtonFace(string label, string hint, bool primary)
    {
        var face = new StackPanel { Orientation = Orientation.Horizontal };
        face.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
        if (hint.Length == 0) return face;
        TextBlock key = hint == "Enter" ? new IconGlyph { Symbol = "return" } : new TextBlock { Text = hint };
        if (key is IconGlyph) key.SetResourceReference(WidthProperty, "Design.type.caption.size");
        key.VerticalAlignment = VerticalAlignment.Center;
        key.FontWeight = FontWeights.Normal;
        key.SetResourceReference(FontSizeProperty, "Design.type.caption.size");
        if (!primary) key.SetResourceReference(ForegroundProperty, "YaacMuted");
        key.Margin = new Thickness(InteractionSurface.Metric("space.s"), 0, 0, 0);
        face.Children.Add(key);
        return face;
    }
}
