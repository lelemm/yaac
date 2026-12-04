using System.Windows;
using System.Windows.Input;

namespace Yaac.WpfPreview.Views;

public partial class TranscriptView
{
    private bool hasTranscriptDisclosures;

    // Keep the ListBox's native tab group for links and row actions. This sibling stop
    // exposes the visible source bubbles and context toggles in transcript order.
    private IEnumerable<(int Index, FrameworkElement Control)> VisibleTranscriptDisclosures()
    {
        if (!hasTranscriptDisclosures || !IsVisible || viewport is not { } area) yield break;
        var clip = new Rect(area.RenderSize);
        foreach (var (row, container) in RealizedContainers())
        {
            if (!row.HasDisclosure || FindVisual<TranscriptRowView>(container) is not { } view) continue;
            if (VisibleInViewport(view.SourceBubble, area, clip))
                yield return (row.Index, view.SourceBubble!);
            if (VisibleInViewport(view.ContextFocusControl, area, clip))
                yield return (row.Index, view.ContextFocusControl!);
        }
    }

    private static bool VisibleInViewport(FrameworkElement? control, UIElement area, Rect clip)
    {
        if (control is not { IsVisible: true, IsEnabled: true }) return false;
        var bounds = new Rect(control.TranslatePoint(new Point(), area), control.RenderSize);
        bounds.Intersect(clip);
        return bounds is { Width: > 0, Height: > 0 };
    }

    private void UpdateTranscriptDisclosuresTabStop() => TranscriptDisclosuresTabStop.Visibility =
        VisibleTranscriptDisclosures().Any() ? Visibility.Visible : Visibility.Collapsed;

    private FrameworkElement[] TranscriptDisclosuresInOrder() => VisibleTranscriptDisclosures()
        .OrderBy(entry => entry.Index).Select(entry => entry.Control).ToArray();

    private void TranscriptDisclosuresTabEntered(object sender, KeyboardFocusChangedEventArgs args)
    {
        var backwards = Keyboard.Modifiers == ModifierKeys.Shift;
        var controls = TranscriptDisclosuresInOrder();
        var entry = backwards ? controls.LastOrDefault() : controls.FirstOrDefault();
        if (entry?.Focus() != true) MovePastTranscriptDisclosures(backwards);
    }

    private void TranscriptDisclosuresTabKey(object sender, KeyEventArgs args)
    {
        if (args.Key != Key.Tab || Keyboard.Modifiers is not (ModifierKeys.None or ModifierKeys.Shift)
            || !Rows.IsKeyboardFocusWithin || Keyboard.FocusedElement is not FrameworkElement focused)
            return;
        if (focused is not MessageBubble { HasSource: true }
            && FindAncestor<TranscriptRowView>(focused)?.ContextFocusControl != focused)
            return;
        var backwards = Keyboard.Modifiers == ModifierKeys.Shift;
        var controls = TranscriptDisclosuresInOrder();
        var current = Array.IndexOf(controls, focused);
        var next = backwards
            ? (current < 0 ? controls.Length - 1 : current - 1)
            : current + 1;
        args.Handled = next >= 0 && next < controls.Length
            ? controls[next].Focus()
            : MovePastTranscriptDisclosures(backwards);
    }

    private bool MovePastTranscriptDisclosures(bool backwards) => TranscriptDisclosuresTabStop.MoveFocus(
        new TraversalRequest(backwards ? FocusNavigationDirection.Previous : FocusNavigationDirection.Next));
}
