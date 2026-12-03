using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using System.Windows.Media;

namespace Yaac.WpfPreview.Views;

internal static class SidebarJson
{
    internal static JsonElement Get(this JsonElement value, string name) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var property)
            ? property : default;

    internal static string Text(this JsonElement value, string name) =>
        value.Get(name) is { ValueKind: JsonValueKind.String } text ? text.GetString() ?? "" : "";

    internal static bool Flag(this JsonElement value, string name) =>
        value.Get(name).ValueKind == JsonValueKind.True;

    internal static IEnumerable<JsonElement> Items(this JsonElement value) =>
        value.ValueKind == JsonValueKind.Array ? value.EnumerateArray() : [];

    internal static object? Tip(this string value) => value.Length == 0 ? null : value;
}

internal sealed record SidebarAction(string Id, string Label, bool Enabled, bool? Checked,
    string Detail, IReadOnlyList<SidebarAction> Children, bool Danger = false, string Shortcut = "")
{
    public static SidebarAction Gap { get; } = new("", "", false, null, "", []);

    public bool IsSeparator => Id.Length == 0 && Label.Length == 0;
    public object? ToolTip => Detail.Tip();

    public static SidebarAction? Read(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Object)
            return null;
        bool? @checked = value.Get("checked").ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => null,
        };
        return new(value.Text("id"), value.Text("label"), value.Flag("enabled"), @checked,
            value.Text("detail"), ReadList(value.Get("children")), value.Flag("danger"), value.Text("shortcut"));
    }

    public static IReadOnlyList<SidebarAction> ReadList(JsonElement value) =>
        value.Items().Select(Read).OfType<SidebarAction>().ToArray();
}

internal sealed record SidebarSelectorMenu(string Scope, string Heading, IReadOnlyList<SidebarAction> Items)
{
    public static SidebarSelectorMenu Empty { get; } = new("", "", []);

    public static SidebarSelectorMenu Read(JsonElement value, JsonElement legacy, string scope, string heading)
    {
        if (value.ValueKind != JsonValueKind.Object)
            return new(scope, heading, SidebarAction.ReadList(legacy));

        var items = new List<SidebarAction>();
        foreach (var entry in value.Get("entries").Items())
        {
            switch (entry.Text("type"))
            {
                case "header":
                    heading = entry.Text("label");
                    break;
                case "gap":
                    items.Add(SidebarAction.Gap);
                    break;
                case "item":
                    items.Add(new SidebarAction(entry.Text("id"), entry.Text("label"), true, entry.Flag("checked"),
                        entry.Text("detail"), [], Shortcut: entry.Text("trailing")));
                    break;
            }
        }
        return new(value.Text("scope"), heading, items);
    }
}

internal sealed class SidebarActions
{
    private string? signature;
    public IReadOnlyList<SidebarAction> Items { get; private set; } = [];

    public bool Update(JsonElement value)
    {
        string? next = value.ValueKind == JsonValueKind.Array ? value.GetRawText() : null;
        if (next == signature)
            return false;
        signature = next;
        Items = SidebarAction.ReadList(value);
        return true;
    }
}

internal enum SidebarItemKind { Row, Header, Status, More }

internal sealed class SidebarItem(SidebarItemKind kind, string id) : INotifyPropertyChanged
{
    private string? signature;
    private bool collapsed;
    private bool multi;
    private bool menuOpen;
    private bool dropTarget;

    public event PropertyChangedEventHandler? PropertyChanged;
    public string Id { get; } = id;
    public SidebarItemKind Kind { get; } = kind;
    public string SectionId { get; private set; } = "";
    public bool GappedHeader { get; private set; }
    public double Height => Kind == SidebarItemKind.Header ? (InteractionSurface.Metric("row.one") + (GappedHeader ? 8 : 0))
        : InteractionSurface.Metric(State.HasLine2 ? "row.two" : "row.one");
    public SidebarItemState State { get; private set; } = new();
    public bool IsMulti => multi;
    public bool IsMenuOpen => menuOpen;
    public bool IsDropTarget => dropTarget;

    public void Update(JsonElement value, string sectionId, bool isCollapsed = false, bool gapped = false)
    {
        string next = value.GetRawText();
        SectionId = sectionId;
        if (signature == next && collapsed == isCollapsed && GappedHeader == gapped)
            return;
        bool gapChanged = GappedHeader != gapped;
        double oldHeight = Height;
        signature = next;
        collapsed = isCollapsed;
        GappedHeader = gapped;
        State = new(Kind, value, collapsed);
        Changed(nameof(State));
        if (Height != oldHeight)
            Changed(nameof(Height));
        if (gapChanged)
            Changed(nameof(GappedHeader));
    }

    public void UpdateStatus(string title, string tone = "")
    {
        if (State.Title == title && State.Tone == tone)
            return;
        State = new SidebarItemState { Title = title, Tone = tone };
        Changed(nameof(State));
    }

    public void SetMulti(bool value) => SetFlag(ref multi, value, nameof(IsMulti));
    public void SetMenuOpen(bool value) => SetFlag(ref menuOpen, value, nameof(IsMenuOpen));
    public void SetDropTarget(bool value) => SetFlag(ref dropTarget, value, nameof(IsDropTarget));

    private void SetFlag(ref bool field, bool value, string property)
    {
        if (field == value)
            return;
        field = value;
        Changed(property);
    }

    private void Changed(string property) => PropertyChanged?.Invoke(this, new(property));
}

internal sealed class SidebarItemState
{
    private static readonly IReadOnlyDictionary<string, SidebarAction> NoDrops =
        new Dictionary<string, SidebarAction>();

    public SidebarItemState() { }

    public SidebarItemState(SidebarItemKind kind, JsonElement value, bool collapsed)
    {
        if (kind == SidebarItemKind.More)
        {
            Primary = SidebarAction.Read(value);
            Title = Primary?.Label ?? "";
            Detail = Primary?.Detail ?? "";
            return;
        }

        Actions = SidebarAction.ReadList(value.Get("actions"));
        if (kind == SidebarItemKind.Header)
        {
            var header = value.Get("projection");
            bool projected = header.ValueKind == JsonValueKind.Object;
            Title = projected ? header.Text("name") : value.Text("label");
            Machine = value.Text("machine");
            Connection = value.Text("connection");
            Tone = value.Text("tone");
            Detail = projected ? header.Text("connectionDetail") : value.Text("detail");
            GroupTarget = projected ? header.Text("target") :
                Machine.Length > 0 && Connection.Length > 0 ? $"{Machine} · {Connection}" : Machine + Connection;
            Temporary = projected ? header.Flag("temporary") : value.Flag("temporary");
            OlderDaemon = projected ? header.Flag("older") : value.Flag("olderDaemon");
            Toggle = SidebarAction.Read(value.Get("toggle"));
            Primary = SidebarAction.Read(value.Get("primary"));
            var groupCount = projected ? header.Get("count") : value.Get("count");
            if (groupCount is { ValueKind: JsonValueKind.Number } count && count.GetInt32() > 0)
            {
                string n = count.GetInt32().ToString();
                if (Title.EndsWith(" · " + n, StringComparison.Ordinal)) Title = Title[..^(3 + n.Length)];
                CountButton = value.Text("style") == "G2";
                if (CountButton)
                {
                    GroupCount = n;
                    GroupSign = collapsed ? "+" : "−";
                }
                else if (projected ? header.Flag("folded") : collapsed) Title += " · " + n;
            }
            return;
        }

        var projection = new ListRowProjection(value.Get("projection"));
        var display = projection.View;
        var lead = projection.Lead;
        Title = projection.Available ? display.Text("title") : value.Text("title");
        Right = projection.Available ? display.Text("trailing") : value.Text("right");
        Status = projection.Available ? lead.Text("word") : value.Text("status");
        CopyId = value.Text("copyId");
        Tone = projection.Available ? lead.Text("mark") : value.Text("tone");
        Glyph = value.Text("glyph");
        Fast = projection.Available ? lead.Flag("fast") : value.Flag("fast");
        Ultrafast = projection.Available ? lead.Flag("ultrafast") : value.Flag("ultrafast");
        Detail = value.Text("detail");
        Selected = value.Flag("selected");
        Unseen = projection.Available ? display.Flag("unread") : value.Flag("unseen");
        UnreadDot = value.Get("unreadDot").ValueKind != JsonValueKind.False;
        ReadOnly = projection.Available ? display.Flag("locked") : value.Flag("readOnly");
        Muted = projection.Available ? display.Flag("quiet") : value.Flag("muted");
        Forked = projection.Available ? display.Flag("forked") : value.Flag("forked");
        Draggable = value.Flag("draggable");
        Badge = !projection.Available || projection.Meta("pr").ValueKind == JsonValueKind.Object
            ? PullRequestBadgeState.Read(value.Get("badge")) : null;
        PrPriority = projection.DropPriority("pr", 2);
        PrTailPriority = projection.DropPriority("prState", 3);
        PrTail = projection.Meta("prState").Text("text");
        BranchMinChars = value.Get("branchMinChars") is { ValueKind: JsonValueKind.Number } minimum ? minimum.GetInt32() : 0;
        GitPriority = projection.DropPriority("git", 1);
        HarnessName = value.Text("providerName");
        HarnessLogo = AgentsRow.ReadLogo(value.Text("logo"));
        HarnessColor = value.Text("logoColor") is { Length: > 0 } harnessColor
            ? AgentsRow.ReadColor(harnessColor) : Palette.Brush("YaacText");

        if (value.Get("drops") is { ValueKind: JsonValueKind.Object } drops)
        {
            var actions = new Dictionary<string, SidebarAction>(StringComparer.Ordinal);
            foreach (var destination in drops.EnumerateObject())
            {
                if (SidebarAction.Read(destination.Value) is { } action)
                    actions[destination.Name] = action;
            }
            Drops = actions;
        }

        if (value.Get("line2") is not { ValueKind: JsonValueKind.Object } line)
            return;
        HasLine2 = true;
        var provider = projection.Meta("provider");
        Provider = projection.Available ? provider.Text("name") : line.Text("provider");
        ProviderLogo = AgentsRow.ReadLogo(line.Text("logo"));
        ProviderLogoColor = line.Text("logoColor") is { Length: > 0 } color
            ? AgentsRow.ReadColor(color) : Palette.Brush("YaacMuted");
        if (HarnessLogo is null && ProviderLogo is not null)
        {
            HarnessLogo = ProviderLogo;
            HarnessColor = line.Text("logoColor") is { Length: > 0 } ? ProviderLogoColor : Palette.Brush("YaacText");
        }
        Branch = projection.Available ? projection.Meta("branch").Text("name") : line.Text("branch");
        Added = projection.Available ? projection.GitPart("added") : Count(line, "added", "+");
        Modified = projection.Available ? projection.GitPart("modified") : Count(line, "modified", "~");
        Deleted = projection.Available ? projection.GitPart("deleted") : Count(line, "deleted", "−");
        Ahead = projection.Available ? projection.GitPart("ahead") : Count(line, "ahead", "↑");
        Behind = projection.Available ? projection.GitPart("behind") : Count(line, "behind", "↓");
        Workers = projection.Available ? Count(display.Get("metaTrailing"), "count", "") : Count(line, "workers", "");
    }

    public string ProviderInitial => string.IsNullOrWhiteSpace(Provider) ? "" : System.Globalization.StringInfo.GetNextTextElement(Provider).ToUpperInvariant();
    public string Title { get; init; } = "";
    public string Detail { get; } = "";
    public string Right { get; } = "";
    public string Status { get; } = "";
    public string CopyId { get; } = "";
    public string Tone { get; init; } = "";
    public string Glyph { get; } = "";
    public bool Selected { get; }
    public bool Unseen { get; }
    public bool UnreadDot { get; }
    public bool Muted { get; }
    public bool ReadOnly { get; }
    public bool Forked { get; }
    public bool Draggable { get; }
    public string Machine { get; } = "";
    public string Connection { get; } = "";
    public bool Temporary { get; }
    public bool OlderDaemon { get; }
    public string GroupTarget { get; } = "";
    public bool CountButton { get; }
    public string GroupSign { get; } = "";
    public string GroupCount { get; } = "";
    public bool HasActions => Actions.Count > 0;
    public bool HasToggle => Toggle is not null;
    public SidebarAction? Toggle { get; }
    public SidebarAction? Primary { get; }
    public PullRequestBadgeState? Badge { get; }
    public int PrPriority { get; }
    public int PrTailPriority { get; }
    public string PrTail { get; } = "";
    public int BranchMinChars { get; }
    public int GitPriority { get; }
    public string HarnessName { get; } = "";
    public Geometry? HarnessLogo { get; }
    public Brush? HarnessColor { get; }
    public string HarnessInitial => HarnessName.Length > 0 ? StringInfo.GetNextTextElement(HarnessName) : "·";
    public IReadOnlyList<SidebarAction> Actions { get; } = [];
    public IReadOnlyDictionary<string, SidebarAction> Drops { get; } = NoDrops;
    public bool HasLine2 { get; }
    public string Provider { get; } = "";
    public Geometry? ProviderLogo { get; }
    public Brush? ProviderLogoColor { get; }
    public string Branch { get; } = "";
    public bool HasBranch => Branch.Length > 0;
    public bool HasWorkers => Workers.Length > 0;
    public string Added { get; } = "";
    public string Modified { get; } = "";
    public string Deleted { get; } = "";
    public string Ahead { get; } = "";
    public string Behind { get; } = "";
    public string Workers { get; } = "";

    public string MarkIcon => Tone switch
    {
        "needs" or "needs you" or "needsYou" => "needs-you",
        "waiting" or "background" or "paused" or "failed" or "done" => Tone,
        _ => "",
    };
    public string Mark => Glyph.Length > 0 ? Glyph : Tone switch
    {
        "waiting" => "⌛",
        "background" => ">_",
        "needs" or "needsYou" or "needs you" => "!",
        "paused" => "Ⅱ",
        "failed" => "×",
        "done" => "✓",
        _ => "",
    };

    public bool Fast { get; }
    public bool Ultrafast { get; }

    public bool MarkDanger => Tone is "needs" or "needsYou" or "needs you" or "failed";
    public bool Dimmed => Muted || Tone is "offline" or "off";
    public string AccessibilityStatus => string.Join(" · ", new[]
    {
        Status, Unseen ? "Unread" : "", ReadOnly ? "Read-only" : "", Muted ? "Muted" : "",
        Selected ? "Open thread" : "", Right,
    }.Where(part => part.Length > 0));
    public object? ToolTip => (Detail.Length > 0 ? Detail : AccessibilityStatus).Tip();

    private static string Count(JsonElement value, string name, string prefix) =>
        value.Get(name) is { ValueKind: JsonValueKind.Number } count
        && count.TryGetUInt32(out uint number) && number > 0
            ? prefix + number.ToString(CultureInfo.CurrentCulture) : "";

}
