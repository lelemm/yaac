using System.Text.Json;

namespace Yaac.WpfPreview.Views;

/// Reads the typed view emitted by yaac_core::row_view. The templates supply renderer-specific
/// controls and receive only the geometry-independent copy, tones and priorities from here.
internal sealed class ListRowProjection(JsonElement view)
{
    private readonly Dictionary<string, JsonElement> metadata = view.Get("meta").Items()
        .ToDictionary(item => item.Text("type"), StringComparer.Ordinal);

    internal bool Available => view.ValueKind == JsonValueKind.Object;
    internal JsonElement View => view;
    internal JsonElement Lead => view.Get("lead");
    internal JsonElement Meta(string type) => metadata.GetValueOrDefault(type);
    internal bool HasMeta => metadata.Count > 0;
    internal string GitPart(string kind) => Meta("git").Get("parts").Items()
        .FirstOrDefault(part => part.Text("kind") == kind).Text("text");

    // The shared projection drops lowest priority first. The existing WPF panel uses
    // descending positive priorities and reserves zero for required items.
    internal int DropPriority(string kind, int fallback) => !Available ? fallback :
        Meta(kind).Get("drop") is { ValueKind: JsonValueKind.Number } number ? int.MaxValue - number.GetInt32() : 0;
}
