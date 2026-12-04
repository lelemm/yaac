# Shared custom-theme capture state

Windows job `ea9ca1c8e10d4a73bf1bf3a24305feed` used exact package `e182b6e2123b9a2240ad2b4c45c63f822629e12f`. The Appearance fixture activates the selected catalog theme through the same scene setup on both renderers. It does not modify installed themes or a regular profile.

| Scene | Diagnostic deltas per theme | Strict deltas per theme | Exact RGB pixels changed |
| --- | ---: | ---: | ---: |
| Custom palette | 3 → 0 | 17 → 16 | 99.94% → 1.95–1.96% |
| Standard Appearance | 0 | 16 | 1.81–1.82% |

Both pairs use the pinned shipping reference. The 14 Linux Appearance rerenders have identical decoded pixels and anchor JSON. The checker excluded no regions. This checkpoint addresses fixture selection. Importing a custom theme and editing its colors were not exercised.
