using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;

namespace Yaac.WpfPreview;

internal static class DesignResources
{
    private static string? signature;
    internal static JsonElement Colors { get; private set; }

    internal static void Initialize()
    {
        // A snapshot of the controller's built-in table covers startup and older peers.
        using var stream = Application.GetResourceStream(new Uri("Assets/design.json", UriKind.Relative)).Stream;
        using var doc = JsonDocument.Parse(stream);
        Apply(doc.RootElement);
    }

    internal static void Apply(JsonElement design)
    {
        if (design.ValueKind != JsonValueKind.Object || !design.TryGetProperty("metrics", out var metrics)
            || !design.TryGetProperty("colors", out var colors)) return;
        var raw = design.GetRawText();
        if (signature == raw) return;
        signature = raw;
        Colors = colors.Clone();
        Install(metrics, "Design.");
        if (metrics.TryGetProperty("menu", out var menu) && metrics.TryGetProperty("line", out var line))
            Application.Current.Resources["Design.menu.innerPadding"] = new Thickness(
                Math.Max(0, menu.GetProperty("pad").GetDouble() - line.GetProperty("hairline").GetDouble()));
    }

    private static void Install(JsonElement obj, string prefix)
    {
        var resources = Application.Current.Resources;
        foreach (var property in obj.EnumerateObject())
        {
            var key = prefix + property.Name;
            if (property.Value.ValueKind == JsonValueKind.Object)
            {
                Install(property.Value, key + ".");
                continue;
            }
            if (property.Value.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                resources[key] = property.Value.GetBoolean() ? FontWeights.Bold : FontWeights.Normal;
                continue;
            }
            if (key == "Design.drawn.bolt.points" && property.Value.ValueKind == JsonValueKind.Array)
            {
                var points = new PointCollection();
                foreach (var xy in property.Value.EnumerateArray())
                    points.Add(new Point(xy[0].GetDouble(), xy[1].GetDouble()));
                points.Freeze();
                resources[key] = points;
                continue;
            }
            if (prefix == "Design.icons.")
            {
                resources[key] = char.ConvertFromUtf32(property.Value.GetInt32());
                continue;
            }
            if (property.Value.ValueKind != JsonValueKind.Number || !property.Value.TryGetDouble(out var value)) continue;
            resources[key] = value;
            resources[key + ".thickness"] = new Thickness(value);
            resources[key + ".corners"] = new CornerRadius(value);
            resources[key + ".grid"] = new GridLength(value);
            resources[key + ".vertical"] = new Thickness(0, value, 0, value);
            resources[key + ".horizontal"] = new Thickness(value, 0, value, 0);
            resources[key + ".top"] = new Thickness(0, value, 0, 0);
            resources[key + ".bottom"] = new Thickness(0, 0, 0, value);
        }
    }
}
