using System.ComponentModel;
using System.Text.Json;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace Yaac.WpfPreview;

internal static class Palette
{
    private static readonly Dictionary<string, (SolidColorBrush Brush, Swatch Swatch)> Brushes = new(StringComparer.Ordinal);
    private static string requested = "dark";

    internal static Brush Brush(string name) => Brushes[name].Brush;
    internal static bool FollowsSystem => requested == "system";

    private static JsonElement custom;

    internal static void SetTheme(string theme, JsonElement palette = default)
    {
        custom = theme == "custom" ? palette : default;
        requested = custom.ValueKind == JsonValueKind.Object ? (custom.GetProperty("dark").GetBoolean() ? "dark" : "light") : theme;
        var app = Application.Current;
#pragma warning disable WPF0001 // Preview uses WPF's Fluent control resources.
        var mode = requested switch { "light" => ThemeMode.Light, "system" => ThemeMode.System, _ => ThemeMode.Dark };
        if (app.ThemeMode != mode)
            app.ThemeMode = mode;
#pragma warning restore WPF0001
        Refresh();
    }

    internal static void Refresh()
    {
        var app = Application.Current;
        var light = requested == "light" || requested == "system"
            && app.TryFindResource("ApplicationBackgroundBrush") is SolidColorBrush background
            && background.Color.R + background.Color.G + background.Color.B > 381;
        app.Resources["Design.depth.menu.opacity"] = app.Resources[light ? "Design.depth.menu.light" : "Design.depth.menu.dark"];
        app.Resources["Design.depth.dialog.opacity"] = app.Resources[light ? "Design.depth.dialog.light" : "Design.depth.dialog.dark"];
        var roles = DesignResources.Colors.GetProperty(light ? "light" : "dark");
        app.Resources["Design.depth.scrim"] = app.Resources[light ? "Design.depth.scrimLight" : "Design.depth.scrimDark"];
        foreach (var role in roles.EnumerateObject())
            if (role.Value.ValueKind == JsonValueKind.Number) Set(role.Name, role.Value.GetUInt32());
        void Set(string name, uint value)
        {
            if (custom.ValueKind == JsonValueKind.Object && custom.TryGetProperty(name == "YaacUnread" ? "YaacUnseen" : name, out var rgb))
                value = rgb.GetUInt32();
            var color = Color.FromRgb((byte)(value >> 16), (byte)(value >> 8), (byte)value);
            if (Brushes.TryGetValue(name, out var current))
            {
                current.Swatch.Set(color);
                return;
            }
            var source = new Swatch(color);
            var brush = new SolidColorBrush();
            // A binding keeps brushes mutable even when a template shares them by reference.
            BindingOperations.SetBinding(brush, SolidColorBrush.ColorProperty, new Binding(nameof(Swatch.Color)) { Source = source });
            Brushes[name] = (brush, source);
            app.Resources[name] = brush;
            // Fluent inputs share this focus brush. Use the same outline as YAAC controls.
            if (name == "YaacAccent")
                app.Resources["TextControlBorderBrushFocused"] = brush;
        }
    }

    private sealed class Swatch(Color color) : INotifyPropertyChanged
    {
        public Color Color { get; private set; } = color;
        public event PropertyChangedEventHandler? PropertyChanged;

        public void Set(Color value)
        {
            if (Color == value) return;
            Color = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Color)));
        }
    }
}
