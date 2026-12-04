# Terminal search field

WPF source `8eb2938fd2b946cfc660cc9f6cde84db068ddccb` uses the shared UI font and input colors with the native rounded field. The Rust controller is unchanged from `ad89b1a5`.

Windows paint job `43b8884f6bcd494d8f88328aaabfbefb` shows one diagnostic and four strict deltas per theme in the open search. The query text matches the horizontal position and width. The vertical text bound is still 2.9 DIP above egui, and the input and count widths have fractional strict differences. The closed search fixture has zero diagnostic and zero strict anchor deltas in both themes.

Within the search plate crop (x584 to 952, y458 to 498), exact RGB pixel changes fell from 51.94% to 10.52% dark and 51.92% to 10.48% light. Within the query crop (x592 to 794, y462 to 494), they fell from 99.88% to 5.55% dark and 99.86% to 5.48% light. Whole-frame differences in the open search were 21.51–22.27%.

Native job `73d5c7ac412546ec80e224d12ff0adcc` verified the demo search query in both themes. Enter retained focus in Search with results present. Escape removed the search controls and restored the terminal grid focus. Each trace kept its original foreground HWND. The plan sent no shell commands.
