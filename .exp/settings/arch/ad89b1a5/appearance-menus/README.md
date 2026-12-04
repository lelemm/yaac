# Appearance custom theme and menu baselines

Windows job `d82b7d9ab22545f2ab68302d20f5ecf9` used the exact `ad89b1a5` package and returned six opaque, nonblank captures.

| Fixture | Diagnostic deltas per theme | Strict deltas per theme | Exact RGB pixels changed |
| --- | ---: | ---: | ---: |
| Custom palette | 3 | 17 | 99.94% |
| Theme selector | 13 | 29 | 2.66–2.72% |
| Font selector | 48 | 64 | 6.99–7.15% |

On this checkpoint WPF retained a built-in palette while egui activated the selected custom theme on the same fixture. The theme menu's width differs by 2.78 DIP, shifting its rows horizontally. The font menu captures reflect different installed catalogues on Linux and Windows, in addition to the menu bounds and scroll differences. These are open visual residuals.
