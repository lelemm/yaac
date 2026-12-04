# Sidebar footer evidence

The tested package is `d53c78ea39fbb6e20f7fc895acade1ebf145681d` on the Arch capture VM. Its Release controller SHA-256 is `91a281aaed9f71db16597a889fc2623239a9d6fc933b6008ce1f0d9416ca7cd6`. The self-contained .NET publish and controller used that same source commit. The older WPF captures are under `../evidence/before`.

The pinned egui executable is `f60551cdf60e7111ddbdc6fe366177e2e9729f56`, SHA-256 `a4627ab75454d49991568005bf164b4b36a72e75f9154571ef012db284c97d10`. The Arch candidate, built with default desktop features in the shared Cargo target, has SHA-256 `0dfde41f91a3f5839435229aad33ae106c5dc2005fd8b104ed93e47b469a65e1`. Both ran offscreen with an isolated profile, `--demo fleet --host windows`, zoom 1, and the same eight original fixtures. All 16 pairs retained dimensions, full-frame pixels, region boxes and every geometry anchor. An independent re-run of the pinned executable was also bit-exact across the same metrics. All six anchors transported from the laptop match their Arch re-renders. Two legacy first-run PNGs match the Arch pixels and four legacy popover PNGs differ by 241–711 pixels. The pixel comparison here uses same-host images.

The original fixtures in both themes are `discovery-baseline`, `discovery@long`, `01`, `narrow-720x600-chat`, `narrow-720x600-drawer`, `36@usage`, `narrow-720x600-usage`, and `07`. Eight additional dark/light images cover compact Usage and hub with zero or one account and both actions in the expanded sidebar and manual rail. They use the rebuilt egui as their reference.

`geometry.tsv` compares the maximum absolute difference between matching `[x, y, width, height]` components. The tolerances are 1 DIP for visual and hit bounds and 2 DIP for text. The before and after residual counts in `summary.tsv` use fields present in all three captures. Missing reference fields are counted separately. `pixels.tsv` stores changed RGBA pixel counts for the full frame and rectangular sidebar, settings button, status button, list viewport and popover crops where the reference supplies a box. Cross-renderer frame counts include unrelated surfaces outside the footer. The before and after crops share one fixed clipping rectangle.

The preceding Windows package exposed a contrast problem in light captures. Its sidebar serialized the egui paint cache, which starts in dark mode and is refreshed by egui painting. WPF now projects the effective palette before resolving usage segment fills and monochrome or stale provider glyphs. The first native trial also showed that Enter could display both actions before the scroll viewport's action children could receive focus. The final package defers that focus until the viewport has arranged.

The final wide popover smoke returned nontransparent 1280×800 frames in both themes with identical placement to pinned egui. The first action's background matched at the sampled interior point in both themes, with RGB `43,48,58` in dark and `238,240,243` in light. In the light theme, empty usage segments changed from `55,61,74` to the shared raised pressed color `223,227,233`. The monochrome glyph has dark strokes on the light surface again.

## Geometry and visual comparison

Both themes gave these measurements.

| Surface | Before WPF | Final WPF | Pinned egui |
| --- | ---: | ---: | ---: |
| Compact Needs you top | 469 | 448 | 448 |
| Compact Needs you text maximum error | 20.4 | 0.6 | 0 |
| Discovery Muted row height | 12 | 32 | 32 |
| Discovery long scroll track height | 636 | 672 | 672 |
| Discovery long scroll thumb height | 580.34 | 648.83 | 648.83 |
| Wide Usage and hub popover | absent | [189, 316, 316, 440] | [189, 316, 316, 440] |
| 720×600 Usage and hub popover | absent | [8, 48, 316, 440] | [8, 48, 316, 440] |

Each theme contributes 367 stable fields. Residuals over tolerance fell from 44 to 23 in each theme. Missing reference fields fell from 136 to 96 in each theme. The 46 remaining stable geometry residuals are project or folder group hit boxes and group text. The 192 unreported reference fields comprise 98 group, 70 bar, and 24 row fields. The final expanded list viewport is recorded as an arranged WPF anchor. The scrollbar track and thumb match via the viewport composition.

At 720×600, the 0-, 1-, and 2-account rail status buttons match egui at 32, 56, and 80 DIP high in both themes, with the bottom fixed at y=560. Their Usage and hub popovers measure 176, 352, and 440 DIP high. The Hub heading and target rows remain with zero accounts. The Usage heading, account glyphs, usage bars, percentages, reset times, and target status are visible where applicable. Settings and the hub mark remain visible in the collapsed rail footer.

The final wide popover crop differs from egui at 12,121 dark and 12,103 light pixels. The 720×600 popover crop differs at 12,119 dark and 12,082 light pixels. Insets, bounding boxes, and action highlight are matched independently. Text and icon rasterization and border/shadow pixels remain different. The rail, discovery footer, scrollbar, and popover crop sheets show the changes. The popup can overlap the status crop, so the latter is a fixed pixel region of the frame. The Settings label and usage action names are also recorded in UI Automation. Settings and rail help text comes from the shared footer model. The hover tooltips were checked in source without a native pointer-hover trace.

## Native Windows proof

All recorded key events used the dedicated demo session. The old development trial confirmed that reliably moving focus into the menu required waiting until its scroll viewport had arranged. The final expanded trial matched the 17 menu and footer assertions in each theme. Its remaining assertion referred to a geometry-style identifier instead of the actual Settings About control. The short follow-up matched both Enter steps in each theme and recorded the UIA page title **About** and **Refresh** on the correct native automation ID.

The responsive 720×600 plan verified all seven assertions in each theme. Client bounds were 720×600 at 96 DPI, and the foreground HWND matched for each key. Tab and Shift+Tab traverse the rail footer. Enter and Space open Usage and hub with the first action focused. Escape closes the active menu and restores the Usage and hub button. Play the story opens its own menu, and Escape restores the same opener. The first sizing trial stopped before sending keys because its window remained maximized. The second trial used the worker's corrected window restore command. The compact drawer is covered by its painted fixture. The native 720×600 trace exercises the rail and popup, without the additional drawer-open Escape path.

The manually collapsed rail also matched all 17 assertions in both themes. The trace covers the Tab order, arrow-key wrapping, Home and End, Enter and Space activation, both menu levels' Escape behavior, and the update action's transition to About. Every recorded action key used the foreground renderer window.

All 24 WPF images and anchors passed capture and startup checks across five VM jobs. Minimum image alpha was 254. The two-action diagnostic popover and both action hit boxes match egui exactly in the expanded sidebar and manually collapsed rail in both themes. Its four geometry residuals are additional project group hit/text fields in the 36@usage-actions diagnostic. A dash in a comparison table denotes an unavailable field.

The standalone Settings button passed in both themes in the expanded and manually collapsed sidebar. The final native summary contains 90 matched assertions across the two expanded passes, compact menu, responsive rail, and direct Settings. The two additional key events are the superseded About-selector assertions. All foreground HWNDs in those final sequences matched the intended demo renderer.
