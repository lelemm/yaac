using System.Text.Json;
using System.Windows;
using System.Windows.Input;

namespace Yaac.WpfPreview.Views;

public partial class TranscriptView
{
    private bool hasMessageSourceRows;

    // The ListBox keeps its existing tab group for links and row actions. A sibling in the
    // transcript's tab order gives visible source bubbles their own stop in that same path.
    private IEnumerable<(int Index, MessageBubble Bubble)> VisibleMessageSources()
    {
        if (!hasMessageSourceRows || !IsVisible || viewport is not { } area) yield break;
        var clip = new Rect(area.RenderSize);
        foreach (var (row, container) in RealizedContainers())
        {
            if (row.Data.Value("messageSource").ValueKind != JsonValueKind.Object
                || FindVisual<TranscriptRowView>(container)?.SourceBubble is not { IsVisible: true, IsEnabled: true } bubble)
                continue;
            var bounds = new Rect(bubble.TranslatePoint(new Point(), area), bubble.RenderSize);
            bounds.Intersect(clip);
            if (bounds is { Width: > 0, Height: > 0 }) yield return (row.Index, bubble);
        }
    }

    private void UpdateMessageSourceTabStop() => MessageSourceTabStop.Visibility =
        VisibleMessageSources().Any() ? Visibility.Visible : Visibility.Collapsed;

    private MessageBubble[] MessageSourcesInOrder() => VisibleMessageSources()
        .OrderBy(source => source.Index).Select(source => source.Bubble).ToArray();

    private void MessageSourceTabEntered(object sender, KeyboardFocusChangedEventArgs args)
    {
        var backwards = Keyboard.Modifiers == ModifierKeys.Shift;
        var sources = MessageSourcesInOrder();
        var entry = backwards ? sources.LastOrDefault() : sources.FirstOrDefault();
        if (entry?.Focus() != true) MovePastMessageSources(backwards);
    }

    private void MessageSourceTabKey(object sender, KeyEventArgs args)
    {
        if (args.Key != Key.Tab || Keyboard.Modifiers is not (ModifierKeys.None or ModifierKeys.Shift)
            || Keyboard.FocusedElement is not MessageBubble { HasSource: true } focused
            || !Rows.IsKeyboardFocusWithin)
            return;
        var backwards = Keyboard.Modifiers == ModifierKeys.Shift;
        var sources = MessageSourcesInOrder();
        var current = Array.IndexOf(sources, focused);
        var next = backwards
            ? (current < 0 ? sources.Length - 1 : current - 1)
            : current + 1;
        args.Handled = next >= 0 && next < sources.Length
            ? sources[next].Focus()
            : MovePastMessageSources(backwards);
    }

    private bool MovePastMessageSources(bool backwards) => MessageSourceTabStop.MoveFocus(
        new TraversalRequest(backwards ? FocusNavigationDirection.Previous : FocusNavigationDirection.Next));
}
