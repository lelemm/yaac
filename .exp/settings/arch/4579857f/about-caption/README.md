# About troubleshooting typography

Windows job `db07511931774f2bad1e1e2ba5348e54` captured standard About, the diagnosis error and the completed report from package `4579857f5fca0b9921d119f68f6395a32782b3fd`. Both renderers use the shared caption paragraph line advance. The WPF Support diagnosis label uses the regular UI face from the shared type scale.

| Scene | Diagnostic deltas per theme | Strict deltas per theme | Exact RGB pixels changed |
| --- | ---: | ---: | ---: |
| Standard | 6 | 21 | 2.44–2.45% |
| Diagnosis error | 5 → 4 | 24 → 14 | 2.93–2.95% |
| Report | 27 → 0 | 30 → 7 | 3.14–3.15% |

Standard and diagnosis error diagnostic geometry deltas are the width of live build strings. Report restores the prior three-DIP displacement. Its strict deltas come from rounded fractional fact widths and the one-DIP Copy report width, and the remaining pixels include glyph and control rendering differences.

On Linux the 16 About rerenders preserve decoded pixels and anchors when the three live build-value rectangles are excluded. The exact allowances are the Application Build value and the first two component build values. The 34 Targets, WSL and SSH rerenders have identical decoded pixels and anchor JSON, with no exclusions.

The pre-correction native trace from job `682b87dd430645c2b0876f7836b29bed` records a keyboard difference. Tab from Copy report moved to the window's Minimize button in both themes while the Report textbox remained present. This capture therefore records an open keyboard delta.
