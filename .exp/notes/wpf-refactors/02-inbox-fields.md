# Inbox input and table dialog content

Bring the hosted integrator inbox control and table component to the egui form pattern. Include text and numerical inputs, slider and its readout, multiline and secret fields, labels and hints, validation, compact selection placeholder, radio and toggle rows, image content where paired, table columns, wrapping, spacing, enabled and disabled/checked states, and narrow sizing. Preserve draft values, action wiring, pending/disabled semantics, Tab, selector-level Escape and Dialog-level Escape. Keep general overlay host and unrelated dialog families outside this component.

Returns 19, 20 and 24 identify differences in one hosted form renderer. The WPF radio uses its platform presentation instead of the full-width choice row. The WPF table's unconstrained auto-sized columns and compact rows make the dialog 74 DIP shorter. The environment selector is 200 DIP wide with a tooltip placeholder, whereas egui displays a compact 76.72 DIP selector with visible “Choose...”. Address the shared structure and align the entire component, including partial earlier tweaks to number, slider and switch.

- [Radio evidence](../wpf-disparities-round2/19/brief.md)
- [Table evidence](../wpf-disparities-round2/20/brief.md)
- [Environment selector evidence](../wpf-disparities-round2/24/brief.md)
- [Number field evidence](../wpf-disparities-round2/01/brief.md)
- [Slider evidence](../wpf-disparities-round2/02/brief.md)
- [Switch evidence](../wpf-disparities-round2/25/brief.md)
- [Pinned final round 2 comparisons](../../wpf/parity/round2/final/)

Use the existing Rust shared inbox/dialog descriptors, theme and metrics in yaac-core and the approved egui host's field rendering. Move any missing presentation policy to core instead of duplicating it in WPF. Capture the d-inbox form suite (including d-inbox-inputs, d-inbox-image, d-inbox-table and narrow variants) against pinned shipping egui f60551cd in both themes. Verify visual/hit/text bounds, copy/controls, draft state, Tab/Escape activation, and native startup. Report concrete remaining deltas and code commit.

The WPF boundary is hosted inbox fields and table in Views/DialogLayoutView.cs, their specific control templates, the inbox projection in crates/yaac-app/src/wpf/dialogs.rs and the inbox-only anchor branches in MainWindow.CaptureAnchors.cs. Source of truth is crates/yaac-app/src/dialog* and crates/yaac-core/src/dialog_view.rs plus the shared inbox model. Own field clipboard, focus and value mechanics within the host, leaving shell, sidebar and generic overlay mechanics alone unless coordination is required.
