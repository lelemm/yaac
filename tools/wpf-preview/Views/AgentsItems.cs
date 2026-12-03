using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Yaac.WpfPreview.Views;

public sealed class AgentsTemplates : DataTemplateSelector
{
    public DataTemplate? DockRow { get; set; }
    public DataTemplate? PillRow { get; set; }
    public DataTemplate? PillLabel { get; set; }
    public DataTemplate? Rule { get; set; }
    public DataTemplate? More { get; set; }
    public DataTemplate? Heading { get; set; }
    public DataTemplate? Info { get; set; }
    public DataTemplate? SpawnedBy { get; set; }
    public DataTemplate? Root { get; set; }
    public DataTemplate? Fold { get; set; }
    public DataTemplate? BottomInset { get; set; }

    public override DataTemplate? SelectTemplate(object item, DependencyObject container) => (item as AgentsEntry)?.Kind switch
    {
        "cardRow" or "dockRow" => DockRow,
        "pillRow" => PillRow,
        "pillLabel" => PillLabel,
        "rule" => Rule,
        "more" => More,
        "heading" => Heading,
        "spawnedBy" => SpawnedBy,
        "info" => Info,
        "root" => Root,
        "fold" => Fold,
        "bottomInset" => BottomInset,
        _ => base.SelectTemplate(item, container)
    };
}

internal sealed class AgentsEntry(string kind) : INotifyPropertyChanged
{
    private AgentsData _data = new();
    private bool _expanded;
    private bool _menuOpen;

    public string Kind { get; } = kind;
    public bool IsCard { get; init; }
    public string ExpansionStatus => Expanded ? "Expanded" : "Collapsed";
    public string FoldLabel => Expanded ? "Show fewer" : $"Show {Data.Title} agents";
    public string CommandId { get; set; } = "";
    public string RowId { get; set; } = "";
    public string GroupId { get; set; } = "";
    public IReadOnlyList<AgentsEntry> FoldRows { get; set; } = [];
    public IReadOnlyList<AgentsAction> Actions { get; set; } = [];
    public event PropertyChangedEventHandler? PropertyChanged;

    public AgentsData Data
    {
        get => _data;
        set
        {
            if (_data == value)
                return;
            _data = value;
            PropertyChanged?.Invoke(this, new(nameof(Data)));
            if (Kind == "fold") PropertyChanged?.Invoke(this, new(nameof(FoldLabel)));
        }
    }

    public bool Expanded
    {
        get => _expanded;
        set
        {
            if (_expanded == value)
                return;
            _expanded = value;
            PropertyChanged?.Invoke(this, new(nameof(Expanded)));
            PropertyChanged?.Invoke(this, new(nameof(ExpansionStatus)));
            PropertyChanged?.Invoke(this, new(nameof(FoldLabel)));
        }
    }

    public bool MenuOpen
    {
        get => _menuOpen;
        set
        {
            if (_menuOpen == value)
                return;
            _menuOpen = value;
            PropertyChanged?.Invoke(this, new(nameof(MenuOpen)));
        }
    }
}

internal sealed record AgentsData
{
    public string Title { get; init; } = "";
    public string Tooltip { get; init; } = "";
    public string LastAction { get; init; } = "";
    public string Metadata { get; init; } = "";
    public string Provider { get; init; } = "";
    public string Model { get; init; } = "";
    public string Target { get; init; } = "";
    public int Workers { get; init; }
    public int WorkersPriority { get; init; }
    public int GitPriority { get; init; }
    public int PrTailPriority { get; init; }
    public string PrTail { get; init; } = "";
    public int BranchMinChars { get; init; }
    public string RelationLabel { get; init; } = "";
    public int ModelPriority { get; init; }
    public int TargetPriority { get; init; }
    public bool HasFlow => Flow.Length > 0;
    public bool HasState => MarkLabel.Length > 0;
    public bool HasStateCluster => HasState || HasFlow;
    public bool AttentionWord { get; init; }
    public bool HasWorkers => Workers > 0;
    public bool HasBranch => Branch.Length > 0;
    public string Activity { get; init; } = "";
    public string Age { get; init; } = "";
    public string Flow { get; init; } = "";
    public string Initial { get; init; } = "?";
    public Geometry? Logo { get; init; }
    public Brush LogoColor { get; init; } = Palette.Brush("YaacText");
    public string MarkIcon { get; init; } = "";
    public string Mark { get; init; } = "";
    public string MarkLabel { get; init; } = "";
    public Brush MarkColor { get; init; } = Palette.Brush("YaacMuted");
    public bool Fast { get; init; }
    public bool Ultrafast { get; init; }
    public bool HasSpeed => Fast || Ultrafast;
    public bool ReadOnly { get; init; }
    public string Branch { get; init; } = "";
    public string Added { get; init; } = "";
    public string Modified { get; init; } = "";
    public string Deleted { get; init; } = "";
    public string Ahead { get; init; } = "";
    public string Behind { get; init; } = "";
    public PullRequestBadgeState? Badge { get; init; }
    public bool Attention { get; init; }
    public bool Waiting { get; init; }
    public bool IsSelf { get; init; }
    public bool Unseen { get; init; }
    public bool Running { get; init; }
    public bool Finished { get; init; }
    public bool HasActions { get; init; }
    public bool CanOpen { get; init; }
    public bool HasLogo => Logo is not null;
    public bool HasLastAction => LastAction.Length > 0;
    public bool HasMetadata => Metadata.Length > 0;
    public bool HasAge => Age.Length > 0;
    public bool HasActivity => Activity.Length > 0;
    public bool Failed => MarkIcon == "failed";
}

internal sealed record AgentsGroup(string Id, string Label, string Glyph, int? Count,
    IReadOnlyList<AgentsRow> Rows, JsonElement Docked);

internal sealed record AgentsRow(string Id, string CommandId, string Raw, AgentsData Data,
    IReadOnlyList<AgentsAction> Actions)
{
    private static Brush Muted => Palette.Brush("YaacMuted");
    private static Brush Red => Palette.Brush("YaacFailure");
    private static Brush Green => Palette.Brush("YaacSuccess");
    private static Brush Yellow => Palette.Brush("YaacWarning");

    public static AgentsRow Read(string identity, string id, string raw, JsonElement row)
    {
        var projection = new ListRowProjection(row.Field("projection"));
        var display = projection.View;
        var lead = projection.Lead;
        var state = display.Get("state");
        string title = projection.Available ? display.Text("title") : row.StringField("title", id != "" ? id : "Agent");
        string provider = projection.Available ? projection.Meta("provider").Text("name") : row.StringField("provider");
        string origin = row.StringField("origin");
        bool subagent = row.BoolField("subagent");
        string metadata = Joined(" · ", origin, subagent ? "" : provider, row.StringField("model"), row.StringField("target"));
        string last = row.StringField("lastAction", row.StringField("activity"));
        if (projection.Available)
            last = display.Text("doing");
        else if (subagent)
            last = Joined(" · ", origin, last);

        bool fast = projection.Available ? lead.Flag("fast") : row.BoolField("fast");
        bool ultrafast = projection.Available ? lead.Flag("ultrafast") : row.BoolField("ultrafast");
        bool readOnly = projection.Available ? display.Flag("locked") : row.BoolField("readOnly");
        bool isSelf = projection.Available ? display.Flag("isSelf") : row.BoolField("self");
        string mark = projection.Available ? lead.Text("mark") : row.StringField("mark");
        var (symbol, label, brush) = mark switch
        {
            "needsYou" => ("!", "needs you", Red),
            "running" => ("", "running", RunningSpinner.Ink(fast, ultrafast)),
            "paused" => ("Ⅱ", "paused", Yellow),
            "waiting" => ("⌛", "waiting", Muted),
            "background" => (">_", "background", Muted),
            "done" => ("✓", "done", Green),
            "failed" => ("×", "failed", Red),
            "offline" => ("", "offline", Muted),
            "off" => ("", "off", Muted),
            _ => ("", "", Muted)
        };
        label = projection.Available ? state.Text("text") : row.StringField("markLabel", label);
        var flowDirection = projection.Available ? display.Text("flow") : row.StringField("flow");
        var (flow, transfer) = flowDirection switch
        {
            "out" or "sending" => ("mesh-out", "sending"),
            "in" or "receiving" => ("mesh-in", "receiving"),
            _ => ("", "")
        };

        var actions = row.Array("actions").Select(AgentsAction.Read).OfType<AgentsAction>().ToArray();
        var git = row.Field("git");
        bool unseen = projection.Available ? display.Flag("unread") : row.BoolField("unseen");
        string attention = row.StringField("attention");
        string info = Joined(" · ", isSelf ? "self" : "", label, transfer, attention, unseen ? "unread" : "",
            readOnly ? "read-only" : "", ultrafast ? "Ultrafast" : fast ? "Fast" : "");
        var data = new AgentsData
        {
            CanOpen = id != "" && row.BoolField("canOpen"),
            IsSelf = isSelf,
            Title = title,
            Tooltip = Joined("\n", title, info, row.StringField("markTip"), metadata, row.StringField("activity", last)),
            LastAction = last,
            Metadata = metadata,
            Provider = provider,
            Model = projection.Available ? projection.Meta("model").Text("name") : row.StringField("model"),
            Target = projection.Available ? projection.Meta("target").Text("name") : row.StringField("target"),
            Workers = projection.Available ? projection.Meta("workers").Number("count") : row.Number("workers"),
            WorkersPriority = projection.DropPriority("workers", 1),
            GitPriority = projection.DropPriority("git", 0),
            PrTailPriority = projection.DropPriority("prState", 0),
            PrTail = projection.Meta("prState").Text("text"),
            BranchMinChars = row.Number("branchMinChars"),
            ModelPriority = projection.DropPriority("model", 2),
            TargetPriority = projection.DropPriority("target", 3),
            Activity = row.StringField("activity"),
            Age = projection.Available ? display.Text("trailing") : row.StringField("age"),
            Running = mark == "running",
            // The corner badge: the hourglass, or the prompt of the background mark (P439).
            Waiting = mark is "waiting" or "background",
            Finished = projection.Available ? display.Flag("quiet") : row.BoolField("finished"),
            Attention = row.BoolField("attention") || attention != "" || mark == "needsYou",
            AttentionWord = projection.Available ? state.Text("tone") is "needsYou" or "failed" : mark is "needsYou" or "failed",
            Unseen = unseen,
            HasActions = actions.Length > 0 && (!projection.Available || display.Flag("menu")),
            Initial = provider.Length > 0 ? StringInfo.GetNextTextElement(provider).ToUpperInvariant() : "?",
            Logo = ReadLogo(row.StringField("logo")),
            LogoColor = ReadColor(row.StringField("logoColor")),
            MarkIcon = mark switch
            {
                "needsYou" => "needs-you",
                "paused" or "waiting" or "background" or "done" or "failed" => mark,
                _ => "",
            },
            Mark = symbol,
            MarkLabel = label,
            MarkColor = brush,
            Fast = fast,
            Ultrafast = ultrafast,
            ReadOnly = readOnly,
            Flow = flow,
            Branch = projection.Available ? projection.Meta("branch").Text("name") : git.StringField("branch"),
            Added = Part("added", '+'),
            Modified = Part("modified", '~'),
            Deleted = Part("deleted", '−'),
            Ahead = Part("ahead", '↑'),
            Behind = Part("behind", '↓'),
            Badge = !projection.Available || projection.Meta("pr").ValueKind == JsonValueKind.Object
                ? PullRequestBadgeState.Read(row.Field("badge")) : null
        };
        return new(identity, id, raw, data, actions);

        string Part(string kind, char sign) => projection.Available ?
            PrefixSpace(projection.GitPart(kind)) : WithArrow(git.CountText(kind), sign);

        static string PrefixSpace(string text) => text.Length == 0 ? "" : " " + text;
    }

    private static string Joined(string delimiter, params string[] values) =>
        string.Join(delimiter, values.Where(value => !string.IsNullOrWhiteSpace(value)));

    private static string WithArrow(string text, char arrow)
    {
        if (text == "")
            return "";
        return text.StartsWith(arrow) ? $" {text}" : $" {arrow}{text}";
    }

    private static readonly Dictionary<string, Geometry> Logos = new(StringComparer.Ordinal);

    internal static Geometry? ReadLogo(string path)
    {
        if (path == "")
            return null;
        if (Logos.TryGetValue(path, out var existing))
            return existing;
        try
        {
            var geometry = Geometry.Parse(path);
            geometry.Freeze();
            Logos.Add(path, geometry);
            return geometry;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static Brush Solid(string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }

    internal static Brush ReadColor(string color)
    {
        if (color == "")
            return Palette.Brush("YaacText");
        try
        {
            return Solid(color);
        }
        catch (FormatException)
        {
            return Palette.Brush("YaacText");
        }
    }
}

internal sealed record AgentsAction(string Id, string Label, bool Enabled, bool? Checked, string Detail,
    IReadOnlyList<AgentsAction> Children)
{
    public bool IsSeparator => Id == "" && Label == "" && Children.Count == 0;

    public static AgentsAction? Read(JsonElement action)
    {
        if (action.ValueKind != JsonValueKind.Object)
            return null;
        string id = action.StringField("id");
        return new(id, action.StringField("label", id), action.BoolField("enabled"), action.OptionalFlag("checked"), action.StringField("detail"),
            action.Array("children").Select(Read).OfType<AgentsAction>().ToArray());
    }

    public static AgentsAction? Find(IReadOnlyList<AgentsAction> actions, string id)
    {
        foreach (AgentsAction action in actions)
        {
            if (!action.Enabled)
                continue;
            if (action.Id == id)
                return action;
            if (Find(action.Children, id) is { } found)
                return found;
        }
        return null;
    }
}

internal static class AgentsJson
{
    public static JsonElement Field(this JsonElement item, string key) =>
        item.ValueKind == JsonValueKind.Object && item.TryGetProperty(key, out JsonElement found) ? found : default;

    public static string StringField(this JsonElement item, string key, string fallback = "")
    {
        var value = item.Field(key);
        string? text = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        return string.IsNullOrWhiteSpace(text) ? fallback : text;
    }

    public static IEnumerable<JsonElement> Array(this JsonElement item, string key)
    {
        var value = item.Field(key);
        return value.ValueKind == JsonValueKind.Array ? value.EnumerateArray() : [];
    }

    public static IEnumerable<string> Ids(this JsonElement item, string key) => item.Array(key)
        .Where(value => value.ValueKind == JsonValueKind.String)
        .Select(value => value.GetString() ?? "")
        .Where(id => id.Length > 0);

    public static int? OptionalNumber(this JsonElement item, string key)
    {
        var value = item.Field(key);
        return value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number) ? number : null;
    }

    public static int Number(this JsonElement item, string key, int fallback = 0) =>
        item.OptionalNumber(key) ?? fallback;

    public static string CountText(this JsonElement item, string key)
    {
        string text = item.StringField(key);
        if (text != "")
            return text;
        int count = item.Number(key);
        return count != 0 ? count.ToString(CultureInfo.CurrentCulture) : "";
    }

    public static bool? OptionalFlag(this JsonElement item, string key) => item.Field(key).ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => null
    };

    public static bool BoolField(this JsonElement item, string key, bool fallback = false) =>
        item.OptionalFlag(key) ?? fallback;
}
