# Compact Settings baseline

Windows paint job `e07018b99f92469cad48662a298adb05` used exact package `6b8a5459b4168aadc508af3d4f4f8f76ef41e907`.

| Scene | Diagnostic deltas per theme | Strict deltas per theme | Exact RGB pixels changed |
| --- | ---: | ---: | ---: |
| Targets at 360×480 | 34 | 34 | 9.38–9.40% |
| Keyboard at 720×480 | 5 | 26 | 7.29–9.16% |
| Page menu at 720×600 | 3 | 10 | 5.38–5.62% |

The narrow Targets scene contains a distinct layout mismatch. WPF leaves the SSH title and actions on the same line and truncates the title. egui puts the actions on the next line, shifting target rows down 24 DIP. The other two fixtures have open copy bounds, menu and paint differences as detailed in the reports. These images are offscreen comparisons and do not prove native interaction at the requested compact dimensions.
