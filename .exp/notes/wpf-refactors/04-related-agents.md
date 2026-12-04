# Related agents dock, pill and compact caption

Returns 27 and 28 agree on the related-agents component. WPF does not reserve the compact button's caption space and computes an unrelated floating-pill overflow. The 360 DIP title fixture differs by 49.03 DIP and the 720×600 pill by 51 DIP in height. Match the shared egui position rule, compact caption or strip fallback, fit based on actual conversation height, overflow row and its popup, dock/undock, row typography and activity marks. Include agents and mention controls, keyboard navigation, shortcuts, menus, and clear focus restoration after transitions. Keep the transcript's row renderer and general caption actions outside this scope.

Scope crates/yaac-app/src/wpf/agents.rs, tools/wpf-preview/Views/AgentsView.xaml and partials, MainWindow.Header/Panes agents-only layout hooks, and agent anchors. Use crates/yaac-app/src/agents_ui.rs, shell.rs compact_rect logic, shared yaac-core agents and shell_layout. Move renderer-neutral policy to core when it is currently egui-only. At the 360/720/960 widths make the agents operation reachable without hiding caption controls.

Compare dark/light docked 02, narrow-360x600-details, narrow-720x600-chat, narrow-960x600-browser, feedback F4 live and busy pill, and fullscreen terminal split where height changes. Include the pinned source and archived reviewer fixtures as applicable. Verify native tab order, Esc at each popup/dock level, Shift+F10 on an agent and the same action targets.

[Caption evidence](../wpf-disparities-round2/27/brief.md) · [Pill evidence](../wpf-disparities-round2/28/brief.md) · [Pinned narrow references](../../egui/wpf-parity/f60551cd/narrow/)
