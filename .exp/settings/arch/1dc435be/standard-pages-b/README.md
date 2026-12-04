# Standard Notifications and Keyboard, and the WSL chooser

Windows job `f7d3986d826c4227867adeab7068c3b0` used WPF `1dc435be` and controller `4579857f`. These side-by-side sheets compare both themes to the pinned egui fixtures.

| Scene | Diagnostic deltas per theme | Strict deltas per theme | Exact RGB pixels changed |
| --- | ---: | ---: | ---: |
| Notifications | 0 | 2 | 1.29–1.31% |
| Keyboard | 2 | 41 | 5.60–5.61% |
| Open WSL chooser | 18 | 19 | 7.07–7.15% |

Keyboard diagnostic residuals are the Commander caption and forward-queue shortcut text bounds. The WSL chooser's items start 53 DIP too far left and are 24 DIP narrower. Separate entries cover clipped reason text, extra caption instrumentation and the WPF-only menu surface anchor.
