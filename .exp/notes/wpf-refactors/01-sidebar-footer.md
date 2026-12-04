# Sidebar footer, rail status and scroll viewport

Align WPF's full-width sidebar footer and the compact rail’s footer with the egui component. The compact rail and expanded sidebar must share the source model for account limits, hub, target and update status. Include the visible settings/help copy, usage indicators, status chip, in-window Usage and hub popover and its actions, Tab, Shift+Tab and Escape behavior. Keep matching footer geometry when there are zero, one or multiple usage entries. Match the list viewport and scrollbar before attributing residual scrollbar size to the thumb template. Preserve the existing Settings, demo story and update actions.

Returns 15, 16 and 26 point to the same composition mismatch. The compact WPF rail omits the 32 DIP hub cell under 24 DIP per-account cells, putting Needs you 21 DIP down in the 720×600 fixture. The full sidebar places the usage meter above Settings, clipping the Muted group to 12 DIP out of 32. The scrollbar track and thumb are shorter as a consequence of layout and scrollable content. Build the footer component against the egui pattern, including other states, instead of targeting those three bounds separately.

- [Needs you evidence](../wpf-disparities-round2/15/brief.md)
- [Scrollbar evidence](../wpf-disparities-round2/16/brief.md)
- [Muted heading evidence](../wpf-disparities-round2/26/brief.md)
- [Pinned final round 2 comparisons](../../wpf/parity/round2/final/)
- [Early shared layout draft](01-shared-layout-draft.patch), an optional starting point that was never built or committed.

The source of truth is the approved egui footer in sidebar.rs, compact footer in strip.rs, usage layout in ux_side.rs and account projection in limits_ui.rs. Reuse yaac-core limits and design tokens and move any missing copy, ordering, or layout policy to a shared core descriptor. Write to the sidebar and rail regions only, keeping unrelated shell code out.

Capture before and after with pinned shipping egui f60551cd, especially discovery-baseline, discovery@long, a normal shell fixture, narrow-720x600-chat and narrow-720x600-drawer in both themes. Cover populated and empty availability and the visible popover through existing fixtures or corresponding paired diagnostic fixtures. Report measurements, keyboard results, startup, and all remaining deltas.

The WPF boundary is Views/SidebarView.xaml and its footer handler, Views/UsageMeter.cs, the RailNeeds/usage/settings region of MainWindow.xaml, the data and action regions of wpf/sidebar_view.rs and MainWindow's sidebar branch, and the sidebar portion of MainWindow.CaptureAnchors.cs. Replace the row composition and expose actual arranged bounds. Do not rework the general scrollbar template or other users of the menu host without evidence that the shared primitive is the cause. Likely shared home is yaac-core/limits.rs, sidebar.rs and design.rs.
