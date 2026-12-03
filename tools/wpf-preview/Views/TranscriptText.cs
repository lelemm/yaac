using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Yaac.WpfPreview.Views;

internal sealed class TranscriptText : ContentControl
{
    // WPF's FlowDocumentView coerces the RichTextBox page's horizontal padding to 5 DIP.
    private const double RichTextInset = 5;

    private readonly string key;
    private readonly TranscriptRowState state;
    private TextBox? plain;
    private RichTextBox? rich;
    private readonly List<Piece> pieces = new();
    private readonly List<MarkdownTable> tables = new();
    private string text = "";
    private string mode = "";
    private bool setting;
    private double lineHeight => InteractionSurface.Metric($"type.{typeRole}.line");
    private string typeRole = "ui";
    private bool hugText;
    private double? naturalWidth;

    private sealed record Piece(string Kind, string Text, string? Language = null, JsonElement Data = default)
    {
        public bool SameAs(Piece other) => Kind == other.Kind && Text == other.Text && Language == other.Language
            && TranscriptJson.Same(Data, other.Data);
    }

    private static readonly object CodePadding = new();

    public TranscriptText(string key, TranscriptRowState state)
    {
        this.key = key;
        this.state = state;
        Visibility = Visibility.Collapsed;
    }

    internal void SetTypography(string role, bool hug = false)
    {
        hugText = hug;
        typeRole = role;
        SetResourceReference(FontSizeProperty, $"Design.type.{role}.size");
    }

    protected override Size MeasureOverride(Size constraint)
    {
        // FlowDocument fills its page. Give short user messages an intrinsic page width.
        if (hugText && Content is RichTextBox editor)
        {
            var width = naturalWidth ??= MessageWidth(editor.Document);
            if (double.IsFinite(width))
                constraint.Width = Math.Min(constraint.Width, width);
        }
        if (tables.Count > 0 && double.IsFinite(constraint.Width))
            FitTables(constraint.Width);
        return base.MeasureOverride(constraint);
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == FontFamilyProperty || e.Property == FontSizeProperty)
        {
            naturalWidth = null;
            if (tables is { Count: > 0 })
                foreach (var table in tables)
                    table.NaturalWidths = null;
            if (hugText || tables is { Count: > 0 }) InvalidateMeasure();
        }
    }

    private double MessageWidth(FlowDocument document)
    {
        var width = 0.0;
        var density = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        foreach (var block in document.Blocks)
        {
            if (block is not Paragraph paragraph) return double.PositiveInfinity;
            width = Math.Max(width, ParagraphWidth(paragraph, density));
        }
        return Math.Ceiling(width);
    }

    private double ParagraphWidth(Paragraph paragraph, double density)
    {
        if (!CollectRuns(paragraph.Inlines, new StringBuilder(), out var text, out var runs))
            return double.PositiveInfinity;
        if (text.Length == 0) return 0;
        var type = new Typeface(paragraph.FontFamily, paragraph.FontStyle, paragraph.FontWeight, paragraph.FontStretch);
        var measure = new FormattedText(text, CultureInfo.CurrentUICulture, paragraph.FlowDirection,
            type, paragraph.FontSize, Foreground, density);
        foreach (var (run, start) in runs)
        {
            measure.SetFontTypeface(new Typeface(run.FontFamily, run.FontStyle, run.FontWeight, run.FontStretch),
                start, run.Text.Length);
            measure.SetFontSize(run.FontSize, start, run.Text.Length);
        }
        return measure.WidthIncludingTrailingWhitespace + paragraph.Margin.Left + paragraph.Padding.Left;
    }

    private static bool CollectRuns(InlineCollection inlines, StringBuilder builder, out string text,
        out List<(Run Run, int Start)> runs)
    {
        runs = new();
        var supported = Append(inlines, builder, runs);
        text = builder.ToString();
        return supported;

        static bool Append(InlineCollection parts, StringBuilder result, List<(Run, int)> spans)
        {
            foreach (var inline in parts)
            {
                switch (inline)
                {
                    case Run run when run.Text.Length > 0:
                        spans.Add((run, result.Length));
                        result.Append(run.Text);
                        break;
                    case Run:
                        break;
                    case LineBreak:
                        result.Append('\n');
                        break;
                    case Span span when Append(span.Inlines, result, spans):
                        break;
                    default:
                        return false;
                }
            }
            return true;
        }
    }

    private TextBox CreatePlain()
    {
        var box = new TextBox { TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, IsUndoEnabled = false };
        InitializeBox(box);
        box.SelectionChanged += (_, _) =>
        {
            if (!setting && ReferenceEquals(Content, box))
                state.Selection[key] = (box.SelectionStart, box.SelectionLength);
        };
        return box;
    }

    private RichTextBox CreateRich()
    {
        var box = new TranscriptDocument
        {
            Document = new FlowDocument { PagePadding = new Thickness(0), TextAlignment = TextAlignment.Left },
            IsDocumentEnabled = true,
            IsUndoEnabled = false,
        };
        InitializeBox(box);
        box.Margin = new Thickness(-RichTextInset, 0, -RichTextInset, 0);
        BindingOperations.SetBinding(box.Document, TextElement.ForegroundProperty, new Binding(nameof(Foreground)) { Source = this });
        BindingOperations.SetBinding(box.Document, TextElement.FontFamilyProperty, new Binding(nameof(FontFamily)) { Source = this });
        BindingOperations.SetBinding(box.Document, TextElement.FontSizeProperty, new Binding(nameof(FontSize)) { Source = this });
        CommandManager.AddPreviewExecutedHandler(box, (_, e) =>
        {
            if (e.Command == ApplicationCommands.Copy
                && WithoutCodePadding(box.Selection.Start, box.Selection.End) is { } selected)
            {
                Copy(selected);
                e.Handled = true;
            }
        });
        box.SelectionChanged += (_, _) =>
        {
            if (!setting && ReferenceEquals(Content, box))
                state.Selection[key] = (box.Document.ContentStart.GetOffsetToPosition(box.Selection.Start),
                    box.Selection.Start.GetOffsetToPosition(box.Selection.End));
        };
        return box;
    }

    private JsonElement renderedBlocks;

    internal int SelectionLength => Content switch
    {
        TextBox editor => editor.Text.Length,
        RichTextBox editor => editor.Document.ContentStart.GetOffsetToPosition(editor.Document.ContentEnd),
        _ => 0,
    };

    internal int SelectionOffset(Point position)
    {
        if (Content is TextBox plainEditor)
        {
            var point = TranslatePoint(position, plainEditor);
            var index = plainEditor.GetCharacterIndexFromPoint(point, snapToText: true);
            if (index < 0) return 0;
            var trailing = plainEditor.GetRectFromCharacterIndex(index, trailingEdge: true);
            var leading = plainEditor.GetRectFromCharacterIndex(index);
            return !trailing.IsEmpty && Math.Abs(point.X - trailing.X) < Math.Abs(point.X - leading.X)
                ? Math.Min(index + 1, plainEditor.Text.Length) : index;
        }
        if (Content is RichTextBox richEditor)
        {
            var pointer = richEditor.GetPositionFromPoint(TranslatePoint(position, richEditor), snapToText: true);
            if (pointer is not null) return richEditor.Document.ContentStart.GetOffsetToPosition(pointer);
        }
        return 0;
    }

    /// <summary>The word (<paramref name="clicks"/> 2) or paragraph, code line, or list item (3)
    /// under <paramref name="position"/>, in <see cref="SelectionOffset"/>'s offsets.</summary>
    internal (int Start, int End)? ClickRange(Point position, int clicks)
    {
        if (Content is TextBox plainEditor)
        {
            var at = plainEditor.GetCharacterIndexFromPoint(TranslatePoint(position, plainEditor), snapToText: true);
            if (at < 0) return null;
            var text = plainEditor.Text;
            return clicks >= 3 ? SelectionRanges.Block(text, at, line: false) : SelectionRanges.Word(text, at);
        }
        if (Content is not RichTextBox richEditor) return null;
        var point = TranslatePoint(position, richEditor);
        var caret = richEditor.GetPositionFromPoint(point, snapToText: true);
        if (caret?.Paragraph is not { } paragraph) return null;
        // The paragraph's characters and the offset of each: a line break is a newline, and a
        // code block's padding is left out.
        var begin = richEditor.Document.ContentStart;
        var chars = new StringBuilder();
        var offsets = new List<int>();
        for (var pointer = paragraph.ContentStart; pointer is not null && pointer.CompareTo(paragraph.ContentEnd) < 0;
            pointer = pointer.GetNextContextPosition(LogicalDirection.Forward))
        {
            var context = pointer.GetPointerContext(LogicalDirection.Forward);
            if (context == TextPointerContext.Text && !(pointer.Parent is Run { Tag: var tag } && ReferenceEquals(tag, CodePadding)))
            {
                var run = pointer.GetTextInRun(LogicalDirection.Forward);
                var at = begin.GetOffsetToPosition(pointer);
                for (var i = 0; i < run.Length; i++)
                {
                    chars.Append(run[i]);
                    offsets.Add(at + i);
                }
            }
            else if (context == TextPointerContext.ElementStart && pointer.GetAdjacentElement(LogicalDirection.Forward) is LineBreak)
            {
                chars.Append('\n');
                offsets.Add(begin.GetOffsetToPosition(pointer));
            }
        }
        if (offsets.Count == 0) return null;
        // The character under the pointer: the one after the caret, or the one before when the
        // pointer is left of the caret.
        var target = begin.GetOffsetToPosition(caret);
        var index = offsets.FindIndex(o => o >= target);
        if (index < 0) index = offsets.Count - 1;
        else if (index > 0 && point.X < PositionAt(richEditor, offsets[index]).GetCharacterRect(LogicalDirection.Forward).Left)
            index--;
        var (start, end) = clicks >= 3
            ? SelectionRanges.Block(chars.ToString(), index, line: paragraph.Tag is string)
            : SelectionRanges.Word(chars.ToString(), index);
        var from = start < offsets.Count ? offsets[start] : offsets[^1] + 1;
        var to = end > start ? offsets[end - 1] + 1 : from;
        return (from, to);
    }

    internal string SelectionText(int start, int end)
    {
        if (Content is TextBox plainEditor) return plainEditor.Text[start..end];
        if (Content is RichTextBox richEditor)
        {
            var from = PositionAt(richEditor, start);
            var to = PositionAt(richEditor, end);
            return WithoutCodePadding(from, to) ?? new TextRange(from, to).Text;
        }
        return "";
    }

    private static string? WithoutCodePadding(TextPointer start, TextPointer end)
    {
        StringBuilder? text = null;
        var from = start;
        for (var pointer = start; pointer is not null && pointer.CompareTo(end) < 0;
            pointer = pointer.GetNextContextPosition(LogicalDirection.Forward))
        {
            if (pointer.GetPointerContext(LogicalDirection.Forward) != TextPointerContext.Text
                || pointer.Parent is not Run run || !ReferenceEquals(run.Tag, CodePadding))
                continue;

            text ??= new StringBuilder();
            text.Append(new TextRange(from, pointer).Text);
            from = pointer.GetNextContextPosition(LogicalDirection.Forward) ?? end;
            if (from.CompareTo(end) >= 0)
                return text.ToString();
        }
        return text?.Append(new TextRange(from, end).Text).ToString();
    }

    internal void PaintSelection(int start, int end)
    {
        setting = true;
        try
        {
            if (Content is TextBox plainEditor) plainEditor.Select(start, end - start);
            if (Content is RichTextBox richEditor)
                richEditor.Selection.Select(PositionAt(richEditor, start), PositionAt(richEditor, end));
        }
        finally { setting = false; }
    }

    internal IEnumerable<Rect> SelectionRectangles(int start, int end, Rect clip)
    {
        if (Clip is { } ownClip) clip.Intersect(ownClip.Bounds);
        if (Content is TextBox plainEditor)
        {
            var origin = plainEditor.TranslatePoint(new Point(), this);
            for (var index = start; index < end; index++)
            {
                var left = plainEditor.GetRectFromCharacterIndex(index);
                var right = plainEditor.GetRectFromCharacterIndex(index, trailingEdge: true);
                var rect = CharacterBounds(left, right);
                if (!rect.IsEmpty)
                {
                    rect.Offset(origin.X, origin.Y);
                    if (clip.IntersectsWith(rect)) yield return rect;
                }
            }
        }
        else if (Content is RichTextBox richEditor)
        {
            var origin = richEditor.TranslatePoint(new Point(), this);
            var last = PositionAt(richEditor, end);
            var current = PositionAt(richEditor, start);
            while (current is not null && current.CompareTo(last) < 0)
            {
                if (current.GetPointerContext(LogicalDirection.Forward) != TextPointerContext.Text)
                {
                    current = current.GetNextContextPosition(LogicalDirection.Forward);
                    continue;
                }
                var next = current.GetPositionAtOffset(1, LogicalDirection.Backward);
                if (next is null) break;
                var rect = CharacterBounds(current.GetCharacterRect(LogicalDirection.Forward),
                    next.GetCharacterRect(LogicalDirection.Backward));
                if (!rect.IsEmpty)
                {
                    rect.Offset(origin.X, origin.Y);
                    if (clip.IntersectsWith(rect)) yield return rect;
                }
                current = next;
            }
        }
    }

    internal static Rect CharacterBounds(Rect left, Rect right)
    {
        if (left.IsEmpty || right.IsEmpty || Math.Abs(left.Bottom - right.Bottom) > Math.Max(left.Height, right.Height) / 2)
            return Rect.Empty;
        var x = Math.Min(left.X, right.X);
        var y = Math.Min(left.Y, right.Y);
        return new Rect(x, y, Math.Abs(right.X - left.X), Math.Max(left.Bottom, right.Bottom) - y);
    }

    private static TextPointer PositionAt(RichTextBox editor, int offset) =>
        editor.Document.ContentStart.GetPositionAtOffset(offset) ?? editor.Document.ContentEnd;

    public void Show(string value, string format, JsonElement markdown = default)
    {
        if (value == text && format == mode && TranscriptJson.Same(markdown, renderedBlocks))
            return;
        if (value.Length == 0)
        {
            text = value;
            mode = format;
            Visibility = Visibility.Collapsed;
            return;
        }
        renderedBlocks = markdown;
        naturalWidth = null;
        if (hugText) InvalidateMeasure();
        var (start, length) = state.Selection.GetValueOrDefault(key);
        setting = true;
        var previous = Content;
        try
        {
            if (format is "markdown" or "diff" or "code" or "command" or "terminal" or "commandPreview")
            {
                var editor = rich ??= CreateRich();
                Content = editor;
                RenderRich(editor.Document.Blocks, format switch
                {
                    "markdown" => markdown.ValueKind == JsonValueKind.Array
                        ? markdown.Elements().Select(block => new Piece(block.Value("kind").Text(), block.Value("text").Text(),
                            block.Value("language").OptionalText(), block)).ToList()
                        : [new Piece("paragraph", value)],
                    "diff" => [new Piece("diff", value, Data: markdown)],
                    "commandPreview" => [new Piece("commandPreview", value)],
                    // A command's output (P346): the terminal's plain text, never highlighted.
                    "terminal" => [new Piece("code", value, "terminal")],
                    _ => [new Piece("code", value)],
                });
                ((TranscriptDocument)editor).InvalidateSurfaces();
                var begin = editor.Document.ContentStart;
                var total = begin.GetOffsetToPosition(editor.Document.ContentEnd);
                var from = begin.GetPositionAtOffset(Math.Clamp(start, 0, total)) ?? begin;
                var to = begin.GetPositionAtOffset(Math.Clamp(start + length, 0, total)) ?? from;
                editor.Selection.Select(from, to);
            }
            else
            {
                var editor = plain ??= CreatePlain();
                Content = editor;
                editor.SetResourceReference(Control.FontFamilyProperty, YaacFonts.UiResource);
                if (value.StartsWith(editor.Text, StringComparison.Ordinal) && editor.Text.Length > 0)
                    editor.AppendText(value[editor.Text.Length..]);
                else
                    editor.Text = value;
                var clamped = Math.Min(start, value.Length);
                editor.Select(clamped, Math.Min(length, value.Length - clamped));
            }
            if (previous is UIElement { IsKeyboardFocusWithin: true } && !ReferenceEquals(previous, Content))
                ((UIElement)Content).Focus();
            text = value;
            mode = format;
            Visibility = Visibility.Visible;
        }
        finally
        {
            setting = false;
        }
    }

    private void InitializeBox(System.Windows.Controls.Primitives.TextBoxBase box)
    {
        BindingOperations.SetBinding(box, ForegroundProperty, new Binding(nameof(Foreground)) { Source = this });
        BindingOperations.SetBinding(box, FontSizeProperty, new Binding(nameof(FontSize)) { Source = this });
        box.IsReadOnly = true;
        box.IsInactiveSelectionHighlightEnabled = true;
        box.IsReadOnlyCaretVisible = false;
        box.Template = (ControlTemplate)FindResource("YaacTranscriptText");
        box.FocusVisualStyle = null;
        box.BorderThickness = new Thickness(0);
        box.Background = Brushes.Transparent;
        box.Padding = new Thickness(0);
        box.Margin = new Thickness(0);
        box.MinHeight = 0;
        box.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
        box.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        // An explicit null disables WPF's stock editor menu. The transcript routes
        // context input once at the list so a rich text child and its row share one menu.
        box.ContextMenu = null;
    }

    internal System.Windows.Controls.Primitives.TextBoxBase? ContextEditor =>
        Content as System.Windows.Controls.Primitives.TextBoxBase;

    internal string? SelectedText() => Content switch
    {
        TextBox editor => editor.SelectedText,
        RichTextBox editor => WithoutCodePadding(editor.Selection.Start, editor.Selection.End) ?? editor.Selection.Text,
        _ => null,
    };

    internal (string Label, string Text)? CodeAt(Point? point, int? selectionOffset)
    {
        var source = ReferenceEquals(Content, plain) && mode is ("code" or "command") ? text : null;
        if (Content is RichTextBox editor)
        {
            var pointer = point is { } position
                ? editor.GetPositionFromPoint(TranslatePoint(position, editor), snapToText: true)
                : selectionOffset is { } offset ? PositionAt(editor, offset) : editor.Selection.Start;
            source = pointer?.Paragraph?.Tag as string;
        }
        if (source is null) return null;
        var label = mode switch
        {
            "diff" => "Copy diff",
            "commandPreview" => "Copy command",
            "terminal" => "Copy output",
            _ => "Copy code",
        };
        return (label, source);
    }

    internal static void Copy(string? value) => TryCopy(value);

    private static bool TryCopy(string? value)
    {
        if (string.IsNullOrEmpty(value)) return false;
        try { Clipboard.SetText(value); return true; }
        catch (System.Runtime.InteropServices.ExternalException) { return false; }
    }

    private void RenderRich(BlockCollection blocks, List<Piece> next)
    {
        var common = 0;
        while (common < pieces.Count && common < next.Count && pieces[common].SameAs(next[common]))
            common++;
        while (pieces.Count > common)
        {
            var lastBlock = blocks.LastBlock!;
            if (lastBlock is MarkdownTable table) tables.Remove(table);
            blocks.Remove(lastBlock);
            pieces.RemoveAt(pieces.Count - 1);
        }
        if (blocks.LastBlock is { } previous && common < next.Count)
            previous.Margin = FollowingGap(previous.Margin);
        for (var i = common; i < next.Count; i++)
        {
            var piece = next[i];
            var block = BlockFor(piece);
            if (i < next.Count - 1) block.Margin = FollowingGap(block.Margin);
            blocks.Add(block);
            if (block is MarkdownTable table) tables.Add(table);
            pieces.Add(piece);
        }
        if (blocks.LastBlock is { } last)
            last.Margin = new Thickness(last.Margin.Left, 0, last.Margin.Right, 0);
    }

    private static Thickness FollowingGap(Thickness margin) =>
        new(margin.Left, 0, margin.Right, InteractionSurface.Metric("space.m"));

    private Block BlockFor(Piece piece)
    {
        if (piece.Kind == "mermaid") return new BlockUIContainer(new MermaidDiagram(piece.Text));
        if (piece.Kind is "code" or "diff") return CodeBlock(piece);
        if (piece.Kind == "table") return TableFor(piece.Data);
        if (piece.Kind == "commandPreview")
        {
            var command = MonoParagraph(piece.Text);
            command.Inlines.Add(new Run(piece.Text) { Foreground = Foreground });
            return command;
        }

        var paragraph = new Paragraph { Margin = new Thickness(0), Foreground = Foreground, FontSize = FontSize };
        var line = lineHeight;
        if (piece.Kind == "heading")
        {
            paragraph.FontWeight = FontWeights.Bold;
            var role = piece.Data.Value("level").GetInt32() == 1 ? "title" : "section";
            paragraph.FontSize = InteractionSurface.Metric($"type.{role}.size");
            line = InteractionSurface.Metric($"type.{role}.line");
        }
        else if (piece.Kind == "quote")
        {
            paragraph.Foreground = TranscriptColors.Muted;
            paragraph.Padding = new Thickness(InteractionSurface.Metric("space.m"), 0, 0, 0);
        }
        else if (piece.Kind == "item")
        {
            paragraph.Margin = new Thickness(InteractionSurface.Metric("space.s") +
                InteractionSurface.Metric("row.indent") * piece.Data.Value("depth").GetInt32(), 0, 0, 0);
            paragraph.Inlines.Add(new Run(piece.Data.Value("marker").Text() + "  ") { Foreground = TranscriptColors.Muted });
        }
        else if (piece.Kind == "rule")
        {
            paragraph.BorderBrush = TranscriptColors.Rule;
            paragraph.BorderThickness = new Thickness(0, 1, 0, 0);
            paragraph.LineHeight = 4;
        }
        if (piece.Kind != "rule")
        {
            paragraph.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            paragraph.LineHeight = line;
        }
        AddSpans(paragraph, piece.Data.Value("spans"));
        if (piece.Text.Length > 0)
            paragraph.Inlines.Add(new Run(piece.Text) { Foreground = paragraph.Foreground });
        return paragraph;
    }

    private sealed class MarkdownTable : Table
    {
        internal double[]? NaturalWidths { get; set; }
        internal double Density { get; set; }
    }

    private void FitTables(double width)
    {
        var density = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        foreach (var table in tables)
        {
            var columns = table.Columns.Count;
            if (columns == 0) continue;
            if (table.NaturalWidths is not { } widths || table.Density != density)
            {
                widths = new double[columns - 1];
                foreach (var row in table.RowGroups[0].Rows)
                {
                    for (var column = 0; column < widths.Length; column++)
                    {
                        var cell = row.Cells[column];
                        var content = ParagraphWidth((Paragraph)cell.Blocks.FirstBlock!, density);
                        widths[column] = Math.Max(widths[column], Math.Ceiling(content) + cell.Padding.Left + cell.Padding.Right);
                    }
                }
                table.NaturalWidths = widths;
                table.Density = density;
            }
            var share = width / columns;
            var remaining = width;
            for (var column = 0; column < widths.Length; column++)
            {
                var fitted = Math.Min(widths[column], share);
                SetColumnWidth(table.Columns[column], fitted);
                remaining -= fitted;
            }
            // FlowDocument does not reliably distribute star widths alongside absolute columns.
            SetColumnWidth(table.Columns[columns - 1], remaining);
        }
    }

    private static void SetColumnWidth(TableColumn column, double width)
    {
        var desired = new GridLength(width);
        if (column.Width != desired) column.Width = desired;
    }

    private Table TableFor(JsonElement data)
    {
        var table = new MarkdownTable { CellSpacing = 0, Margin = new Thickness(0) };
        var group = new TableRowGroup();
        table.RowGroups.Add(group);
        var head = data.Value("head");
        var hasHeader = head.ValueKind == JsonValueKind.Array && head.GetArrayLength() > 0;
        var rows = data.Value("rows").Elements()
            .Prepend(head).Where(row => row.ValueKind == JsonValueKind.Array && row.GetArrayLength() > 0)
            .ToArray();
        if (rows.Length == 0) return table;
        var columns = rows.Max(row => row.GetArrayLength());
        for (var column = 0; column < columns; column++)
            table.Columns.Add(new TableColumn { Width = new GridLength(1, GridUnitType.Star) });
        var x = InteractionSurface.Metric("space.m");
        var y = InteractionSurface.Metric("space.s");
        var hairline = InteractionSurface.Metric("line.hairline");
        for (var i = 0; i < rows.Length; i++)
        {
            var row = new TableRow();
            group.Rows.Add(row);
            var isHeader = i == 0 && hasHeader;
            var hasHeaderRule = isHeader && rows.Length > 1;
            var top = i == 0 ? 0 : y;
            var bottom = i == rows.Length - 1 ? 0 : y;
            // The header rule starts halfway through the inter-row gap.
            if (i == 1 && hasHeader) top -= hairline;
            for (var column = 0; column < columns; column++)
            {
                var paragraph = new Paragraph
                {
                    Margin = new Thickness(0), Foreground = Foreground, LineHeight = lineHeight,
                    LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                };
                paragraph.SetResourceReference(TextElement.FontSizeProperty, $"Design.type.{typeRole}.size");
                if (column < rows[i].GetArrayLength())
                    AddSpans(paragraph, rows[i][column]);
                var cell = new TableCell(paragraph) { Padding = new Thickness(0, top, x, bottom) };
                if (isHeader) cell.FontWeight = FontWeights.Bold;
                if (hasHeaderRule)
                {
                    cell.BorderBrush = TranscriptColors.Rule;
                    cell.BorderThickness = new Thickness(0, 0, 0, hairline);
                }
                row.Cells.Add(cell);
            }
        }
        return table;
    }

    internal static Button SmallButton(string label)
    {
        var button = new Button
        {
            Content = label,
            Style = (Style)Application.Current.FindResource("YaacSmallQuietButton"),
        };
        button.SetResourceReference(Control.FontFamilyProperty, YaacFonts.UiResource);
        return button;
    }

    internal static Button CopyButton(Func<string> value, string name)
    {
        var button = SmallButton("Copy");
        button.ToolTip = name;
        button.MinWidth = InteractionSurface.Metric("space.xxl") + InteractionSurface.Metric("space.xl");
        AutomationProperties.SetName(button, name);
        var reset = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        reset.Tick += (_, _) =>
        {
            reset.Stop();
            button.Content = "Copy";
        };
        button.Unloaded += (_, _) => reset.Stop();
        button.Click += (_, _) =>
        {
            if (!TryCopy(value())) return;
            button.Content = "Copied";
            reset.Stop();
            reset.Start();
        };
        return button;
    }

    private static Paragraph MonoParagraph(string copyText)
    {
        var paragraph = new Paragraph
        {
            Margin = new Thickness(0),
            FontSize = InteractionSurface.Metric("type.mono.size"),
            LineHeight = InteractionSurface.Metric("type.mono.line"),
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
            Tag = copyText,
        };
        paragraph.SetResourceReference(TextElement.FontFamilyProperty, YaacFonts.CodeResource);
        return paragraph;
    }

    private static Section CodeBlock(Piece piece)
    {
        var diff = piece.Kind == "diff";
        var copyText = piece.Data.Value("copyText").OptionalText() ?? piece.Text;
        var copyLabel = diff ? "Copy diff" : piece.Language == "terminal" ? "Copy output"
            : piece.Language is { Length: > 0 } language ? $"Copy {language} code" : "Copy code";
        var section = new CodeSection
        {
            Margin = new Thickness(0),
            Padding = new Thickness(InteractionSurface.Metric("space.m")),
        };
        var button = CopyButton(() => copyText, copyLabel);
        button.Name = "CodeCopy";
        var copiedText = new FormattedText("Copied", CultureInfo.CurrentUICulture, button.FlowDirection,
            new Typeface(YaacFonts.Ui, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
            button.FontSize, Brushes.Black, VisualTreeHelper.GetDpi(button).PixelsPerDip);
        button.MinWidth = Math.Ceiling(copiedText.Width + button.Padding.Left + button.Padding.Right);
        button.HorizontalContentAlignment = HorizontalAlignment.Left;
        // The document reserves space for Copy. Its hit area sits 8 inside the plate
        // while text starts at the 12-unit code inset.
        var copyOffset = section.Padding.Top - InteractionSurface.Metric("space.s");
        button.RenderTransform = new TranslateTransform(copyOffset, -copyOffset);
        // Opacity preserves the layout slot and keyboard access when the block is at rest.
        var visible = new Style(typeof(Button), button.Style);
        visible.Setters.Add(new Setter(OpacityProperty, 0.0));
        var hover = new DataTrigger { Binding = new Binding(nameof(ContentElement.IsMouseOver)) { Source = section }, Value = true };
        hover.Setters.Add(new Setter(OpacityProperty, 1.0));
        visible.Triggers.Add(hover);
        var focus = new Trigger { Property = IsKeyboardFocusWithinProperty, Value = true };
        focus.Setters.Add(new Setter(OpacityProperty, 1.0));
        visible.Triggers.Add(focus);
        button.Style = visible;

        var paragraph = MonoParagraph(copyText);
        var copy = new Floater
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            Width = button.MinWidth,
            Padding = new Thickness(0),
            Margin = new Thickness(0),
        };
        copy.Blocks.Add(new BlockUIContainer(button) { Margin = new Thickness(0) });
        paragraph.Inlines.Add(copy);
        if (diff)
        {
            var width = piece.Data.Value("prefixWidth");
            var prefix = width.ValueKind == JsonValueKind.Number && width.TryGetInt32(out var count) ? count : 0;
            var first = true;
            foreach (var line in piece.Text.Split('\n'))
            {
                if (!first) paragraph.Inlines.Add(new LineBreak());
                first = false;
                var split = Math.Clamp(prefix, 0, line.Length);
                if (split > 0)
                    paragraph.Inlines.Add(new Run(line[..split]) { Foreground = TranscriptColors.Muted });
                var body = line[split..];
                var color = body.StartsWith('+') ? TranscriptColors.Success
                    : body.StartsWith('-') ? TranscriptColors.Error
                    : split > 0 && body.StartsWith(' ') ? TranscriptColors.Text : TranscriptColors.Muted;
                paragraph.Inlines.Add(new Run(body) { Foreground = color });
            }
        }
        else if (piece.Language == "terminal")
            paragraph.Inlines.Add(new Run(piece.Text) { Foreground = TranscriptColors.Text });
        else
        {
            TranscriptSyntax.Append(paragraph, piece.Text,
                piece.Data.Value("kind").Text() == "code" ? CodePadding : null);
        }

        section.Blocks.Add(paragraph);
        return section;
    }

    private sealed class CodeSection : Section;
    private sealed class InlineCodeRun(string text) : Run(text);

    // Draw the rounded plate behind the document so code and prose keep one text selection.
    private sealed class TranscriptDocument : RichTextBox
    {
        private readonly List<Rect> surfaces = new();
        private readonly List<Rect> inlineSurfaces = new();
        private bool needsSurfaces;
        private double previousWidth;
        private double previousHeight;

        public TranscriptDocument()
        {
            Loaded += (_, _) => LayoutUpdated += UpdateSurfaces;
            Unloaded += (_, _) => LayoutUpdated -= UpdateSurfaces;
        }

        internal void InvalidateSurfaces() => needsSurfaces = true;

        private void UpdateSurfaces(object? sender, EventArgs e)
        {
            if (!needsSurfaces && previousWidth == ActualWidth && previousHeight == ActualHeight) return;
            previousWidth = ActualWidth;
            previousHeight = ActualHeight;
            needsSurfaces = false;
            surfaces.Clear();
            inlineSurfaces.Clear();
            foreach (var section in Document.Blocks.OfType<CodeSection>())
            {
                var paragraph = (Paragraph)section.Blocks.FirstBlock!;
                var first = paragraph.ContentStart.GetNextInsertionPosition(LogicalDirection.Forward);
                var start = first?.GetCharacterRect(LogicalDirection.Forward) ?? Rect.Empty;
                var end = paragraph.ContentEnd.GetCharacterRect(LogicalDirection.Backward);
                if (start.IsEmpty || end.IsEmpty) continue;
                var top = start.Top - section.Padding.Top;
                // The first inline is the floating Copy button. Measure wrapped code lines
                // from the text carets, independently of the button's 24-unit hit area.
                var firstText = paragraph.Inlines.FirstInline?.NextInline?.ContentStart;
                var firstLine = firstText?.GetCharacterRect(LogicalDirection.Forward) ?? end;
                var extraLines = firstLine.IsEmpty ? 0 : Math.Max(0, Math.Round((end.Top - firstLine.Top) / paragraph.LineHeight));
                var height = section.Padding.Top + (1 + extraLines) * paragraph.LineHeight + section.Padding.Bottom;
                surfaces.Add(new Rect(RichTextInset, top, Math.Max(0, ActualWidth - 2 * RichTextInset), height));
            }
            for (var at = Document.ContentStart; at != null; at = at.GetNextContextPosition(LogicalDirection.Forward))
            {
                if (at.GetPointerContext(LogicalDirection.Forward) != TextPointerContext.ElementStart) continue;
                var element = at.GetAdjacentElement(LogicalDirection.Forward);
                if (element is CodeSection block) { at = block.ContentEnd; continue; }
                if (element is not InlineCodeRun run) continue;
                for (var line = run.ContentStart; line.CompareTo(run.ContentEnd) < 0;)
                {
                    var end = line.GetLineStartPosition(1);
                    if (end == null || end.CompareTo(line) <= 0 || end.CompareTo(run.ContentEnd) >= 0)
                        end = run.ContentEnd;
                    var rect = CharacterBounds(line.GetCharacterRect(LogicalDirection.Forward), end.GetCharacterRect(LogicalDirection.Backward));
                    if (!rect.IsEmpty)
                    {
                        rect.Inflate(InteractionSurface.Metric("space.hair"), 0);
                        inlineSurfaces.Add(rect);
                    }
                    line = end;
                }
                at = run.ElementEnd;
            }
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext drawing)
        {
            base.OnRender(drawing);
            var radius = InteractionSurface.Metric("radius.card");
            foreach (var rect in surfaces)
                drawing.DrawRoundedRectangle(TranscriptColors.Code, null, rect, radius, radius);
            var inlineRadius = InteractionSurface.Metric("space.xs");
            foreach (var rect in inlineSurfaces)
                drawing.DrawRoundedRectangle(TranscriptColors.Code, null, rect, inlineRadius, inlineRadius);
        }
    }

    private void AddSpans(Paragraph paragraph, JsonElement spans)
    {
        foreach (var span in spans.Elements())
        {
            var lines = span.Value("text").Text().Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                if (i > 0) paragraph.Inlines.Add(new LineBreak());
                if (lines[i].Length == 0) continue;
                Run run = span.Value("code").Flag() ? new InlineCodeRun(lines[i]) : new Run(lines[i]);
                run.Foreground = paragraph.Foreground;
                if (span.Value("bold").Flag()) run.FontWeight = FontWeights.Bold;
                if (span.Value("italic").Flag()) run.FontStyle = FontStyles.Italic;
                if (run is InlineCodeRun)
                {
                    run.SetResourceReference(TextElement.FontFamilyProperty, YaacFonts.CodeResource);
                    run.SetResourceReference(TextElement.FontSizeProperty, typeRole == "caption" ? "Design.type.caption.size" : "Design.type.mono.size");
                    run.Foreground = TranscriptColors.Text;
                }
                var target = span.Value("link").OptionalText();
                paragraph.Inlines.Add(target is null ? run : Link(run, target));
            }
        }
    }

    private static Inline Link(Inline label, string target)
    {
        if (!Uri.TryCreate(target, UriKind.Absolute, out var uri) || uri.Scheme is not ("https" or "http"))
            { label.ToolTip = target; return label; }
        label.Foreground = TranscriptColors.Link;
        var link = new Hyperlink(label) { Foreground = TranscriptColors.Link, ToolTip = target };
        link.Click += (_, _) =>
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
            }
            catch (System.ComponentModel.Win32Exception) { }
        };
        return link;
    }

}
