# Browser loaded view and terminal search baseline

Windows job `559f70d207444086b94ce7f0f2ae55e6` used WPF `1dc435be` and controller `4579857f`. The wide and narrow Browser fixtures show Connecting… on WPF while egui renders the static Project documentation demo page. The pane pixel differences below reflect that content discrepancy. The terminal search fixture retains genuine paint differences despite close anchors.

| Scene | Diagnostic deltas per theme | Strict deltas per theme | Exact RGB pixels changed |
| --- | ---: | ---: | ---: |
| Browser wide | 1 | 1 | 86.36–86.38% in the pane |
| Browser narrow | 1 | 12 | 86.40–86.43% in the pane |
| Terminal panel search | 1 | 4 | 22.59–23.35% in the full frame |
