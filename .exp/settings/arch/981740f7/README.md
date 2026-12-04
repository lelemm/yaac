# Compact language menu and side-by-side document

Both WPF captures use controller and renderer at `981740f7`. The reference is shipping egui `f60551cd`. The comparison uses 1 DIP geometry and 2 DIP text allowances, with separate strict geometry reports and side-by-side sheets.

| Surface | Diagnostic deltas, dark / light | Strict deltas, dark / light | Whole-frame changed pixels |
| --- | ---: | ---: | ---: |
| Compact language menu | 0 / 0 | 44 / 44 | 5.73–5.99% |
| Side-by-side document | 2 / 2 | 36 / 36 | 21.75–22.02% |

The two document deltas are widths of the horizontal scrollbar thumbs. Their hit bounds agree at the diagnostic tolerance. The compact selector uses native pixel scrolling. Its type-ahead uses shared language strings and timing. The VM keyboard probe allowlist lacks the alphabetic key needed to verify native language type-ahead. Both surfaces still have paint deltas and require scoped review.
