using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;

namespace Yaac.WpfPreview.Views;

/// Exposes the full activity row and its expanded state to keyboard and automation clients.
internal sealed class ActivityDisclosure : InteractionSurface
{
    private bool expanded;
    internal event Action? ToggleRequested;

    internal void SetExpanded(bool value)
    {
        if (value == expanded) return;
        var previous = expanded;
        expanded = value;
        if (UIElementAutomationPeer.FromElement(this) is Peer peer)
            peer.RaisePropertyChangedEvent(ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
                State(previous), State(expanded));
    }

    private static ExpandCollapseState State(bool value) =>
        value ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    private sealed class Peer(ActivityDisclosure row) : FrameworkElementAutomationPeer(row), IExpandCollapseProvider
    {
        protected override string GetClassNameCore() => nameof(ActivityDisclosure);
        protected override AutomationControlType GetAutomationControlTypeCore() =>
            row.Focusable ? AutomationControlType.Button : AutomationControlType.Text;

        public override object? GetPattern(PatternInterface pattern) =>
            pattern == PatternInterface.ExpandCollapse && row.Focusable ? this : base.GetPattern(pattern);

        public ExpandCollapseState ExpandCollapseState => State(row.expanded);
        public void Expand() => Set(true);
        public void Collapse() => Set(false);

        private void Set(bool value)
        {
            if (!row.IsEnabled || !row.Focusable) throw new ElementNotEnabledException();
            if (row.expanded != value) row.ToggleRequested?.Invoke();
        }
    }
}
