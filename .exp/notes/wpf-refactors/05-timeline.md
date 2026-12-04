# Transcript timeline rail and grouped marker cells

Return 30 agrees that the timeline is a component refactor. The WPF rail creates separate 28 DIP marker hits, while egui projects grouped 32 DIP cells from the shared timeline model. Match the rail and its viewport-colocated position, cell grouping and semantics, prompt/spawn/compaction marks, hover and keyboard focus, nested/group chooser actions, behavior when paging, and the jump/read state where affected. Use the unchanged transcript scroll/reporting protocols. Keep the transcript's ordinary row rendering outside scope.

Scope Views/TranscriptView.xaml and its timeline-specific methods/partials, the WPF transcript timeline projection, and timeline capture anchors. Use crates/yaac-app/src/timeline.rs and yaac-core/src/timeline.rs; use the existing grouped-cell model. Round 1's timeline candidate crashed a native window by reading design metrics before the first controller frame. Initialize without requiring those resources before the frame, and verify both native startups. Focus controls must be reached by the same Tab, Up/Down/Home/End, Enter and Escape paths.

Compare both themes in fixture 100 and the pinned F11 spawn/compaction fixtures, plus inside narrow chat, split chat and populated/empty rail variants. Verify controls against the approved references and report strict and diagnostic geometry separately.

[Cell evidence](../wpf-disparities-round2/30/brief.md) · [Timeline exercise and known startup regression](../wpf-disparity-experiment.md) · [Pinned shipping shell references](../../egui/wpf-parity/f60551cd/shell/)
