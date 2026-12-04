# WSL distro chooser alignment

Windows paint job `12ae73cb90b44f929d37fbf46c6ac8b1` uses exact package `54ab79e162675d64c8f7e641483487a36a8ec0ad`. Both renderers use the shared popup alignment, minimum width and caption spacing. Each item now starts at x256 and has the reference 293 DIP visual and hit width. The Ubuntu label fits without truncation.

| Scene | Diagnostic deltas per theme | Strict deltas per theme | Exact RGB pixels changed |
| --- | ---: | ---: | ---: |
| Closed chooser | 8 | 9 | 5.07–5.09% |
| Open chooser | 18 → 9 | 19 → 10 | 5.76–5.82% |

Remaining differences are caption anchors, the WPF menu surface anchor and the reason text bounds below the form. All 34 affected egui captures have identical decoded pixels and anchor JSON to the pinned reference. Both themes passed guarded job `f7035ac72d144dbb85d53ac552d8260d`. Enter opened the chooser and focused Ubuntu, Down focused Debian, and Escape restored focus to the selector. Tab and Shift+Tab traversed to the User field and back. No distro was selected and no change was submitted.
