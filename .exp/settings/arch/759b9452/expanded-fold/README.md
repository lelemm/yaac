# Expanded diff fixture

The shared fixture opens the same unchanged-lines disclosure in WPF and egui. On Windows the initial state is laid out before the snapshot and is retained by the native fold button. The neighbouring collapsed fixture was retaken in the same job.

| Diff fixture | Diagnostic deltas per theme | Strict deltas per theme | Whole-frame changed pixels |
| --- | ---: | ---: | ---: |
| Expanded | 7 | 75 | 25.59–25.84% |
| Collapsed | 2 | 35 | 22.30–22.58% |

Expanded residuals are the clipped last row's gutter anchors and both scrollbar thumbs. The collapsed residuals are the horizontal scrollbar's visual and hit widths. The native expand/refold probe from the preceding checkpoint remains archived. The egui replay compares the same fixture ordering on the same host.
