using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace Yaac.WpfPreview.Views;

internal static class ChatOpenRowTiming
{
    internal enum Stage { Row, Text, Editor }

    internal sealed class Totals(string kind)
    {
        internal readonly HashSet<TranscriptRow> Rows = new();
        internal readonly long[] Ticks = new long[3];
        internal readonly string Kind = kind;
        internal int Requests;
        internal int Overrides;
        internal double? FirstWidth;
        internal bool WidthChanged;
        internal int VisualCount;
        internal int VisualDepth;
        internal int RunCount;
    }

    private static readonly Totals Plain = new("plain");
    private static readonly Totals Activity = new("activity");
    private static readonly Totals Markdown = new("markdown");
    private static readonly Totals Code = new("code");
    private static bool active;

    internal static void Start() => active = true;

    private static Totals? ForRow(TranscriptRow? row) => row?.Id switch
    {
        "newest-prompt" => Plain,
        "~worked:profile-code" => Activity,
        "chat-open-newest-reply" => Markdown,
        "profile-code-reply" => Code,
        _ => null,
    };

    internal static void CheckConstraint(TranscriptRow? row, Size constraint)
    {
        if (!active || ForRow(row) is not { } totals)
            return;
        if (!double.IsFinite(constraint.Width) || constraint.Width <= 0 || !double.IsPositiveInfinity(constraint.Height))
            throw new InvalidOperationException("A profiled row received an unexpected measure constraint.");
        totals.FirstWidth ??= constraint.Width;
        totals.WidthChanged |= Math.Abs(totals.FirstWidth.Value - constraint.Width) > 0.001;
    }

    internal static void Request(TranscriptRow row)
    {
        if (active && ForRow(row) is { } totals)
        {
            totals.Requests++;
            totals.Rows.Add(row);
        }
    }

    internal static Scope Time(TranscriptRow? row, Stage stage)
    {
        if (!active || ForRow(row) is not { } totals)
            return default;
        if (stage == Stage.Row)
            totals.Overrides++;
        return new Scope(totals, stage, Stopwatch.GetTimestamp());
    }

    internal readonly record struct Scope(Totals? Totals, Stage Stage, long Started) : IDisposable
    {
        public void Dispose()
        {
            if (Totals is { } totals)
                totals.Ticks[(int)Stage] += Stopwatch.GetTimestamp() - Started;
        }
    }

    internal static string[] Finish(IEnumerable<(TranscriptRow Row, ListBoxItem Container)> realized)
    {
        active = false;
        if (new[] { Plain, Activity, Markdown, Code }.Any(totals => totals.WidthChanged))
            throw new InvalidOperationException("Profiled row measure width varied with a reserved scrollbar gutter.");
        foreach (var (row, container) in realized)
            if (ForRow(row) is { } totals)
                CountVisuals(container, 1, totals);

        static double Ms(Totals totals, Stage stage) => totals.Ticks[(int)stage] * 1000.0 / Stopwatch.Frequency;
        return new[] { Plain, Activity, Markdown, Code }.Select(totals => JsonSerializer.Serialize(new
        {
            kind = totals.Kind, requests = totals.Requests, overrides = totals.Overrides,
            uniqueRows = totals.Rows.Count, rowMeasureMs = Ms(totals, Stage.Row),
            textMeasureMs = Ms(totals, Stage.Text), editorSetupMs = Ms(totals, Stage.Editor),
            visualCount = totals.VisualCount, visualDepth = totals.VisualDepth, runCount = totals.RunCount,
        })).ToArray();
    }

    private static void CountVisuals(DependencyObject element, int depth, Totals totals)
    {
        totals.VisualCount++;
        totals.VisualDepth = Math.Max(totals.VisualDepth, depth);
        if (element is RichTextBox rich)
            totals.RunCount += CountRuns(rich.Document);
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
            CountVisuals(VisualTreeHelper.GetChild(element, i), depth + 1, totals);
    }
    private static int CountRuns(DependencyObject element)
    {
        var runs = 0;
        foreach (var child in LogicalTreeHelper.GetChildren(element))
        {
            if (child is Run)
                runs++;
            else if (child is TextElement nested)
                runs += CountRuns(nested);
        }
        return runs;
    }

}
