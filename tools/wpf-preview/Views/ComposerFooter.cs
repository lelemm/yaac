using System.Windows;
using System.Windows.Controls;

namespace Yaac.WpfPreview.Views;

/// Keeps the editor's hint and actions on one row when both fit. They can wrap
/// independently when the side pane leaves only a narrow chat column.
public sealed class ComposerFooter : Panel
{
    private bool stacked;

    protected override Size MeasureOverride(Size available)
    {
        var hint = InternalChildren[0];
        var actions = InternalChildren[1];
        var gap = InteractionSurface.Metric("space.xs");
        actions.Measure(available);
        hint.Measure(available);
        var hintWidth = hint.DesiredSize.Width;
        var actionsWidth = actions.DesiredSize.Width;
        stacked = hintWidth > 0 && actionsWidth > 0 && hintWidth + gap + actionsWidth > available.Width;
        var height = stacked
            ? hint.DesiredSize.Height + gap + actions.DesiredSize.Height
            : Math.Max(hint.DesiredSize.Height, actions.DesiredSize.Height);
        return new Size(Math.Min(available.Width, hintWidth + gap + actionsWidth), height);
    }

    protected override Size ArrangeOverride(Size available)
    {
        var hint = InternalChildren[0];
        var actions = InternalChildren[1];
        var hintHeight = hint.DesiredSize.Height;
        var actionsHeight = actions.DesiredSize.Height;
        var actionsWidth = Math.Min(available.Width, actions.DesiredSize.Width);
        var gap = InteractionSurface.Metric("space.xs");
        hint.Arrange(new Rect(0, stacked ? 0 : (available.Height - hintHeight) / 2,
            stacked ? available.Width : Math.Max(0, available.Width - actionsWidth - gap), hintHeight));
        actions.Arrange(new Rect(available.Width - actionsWidth,
            stacked ? hintHeight + gap : (available.Height - actionsHeight) / 2, actionsWidth, actionsHeight));
        return available;
    }
}
