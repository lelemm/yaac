# Inbox review evidence

The UI base is `843972d0b8f80246be418eb947d252cab336f333`. The test packages use renderer `846837585d0108350685cec2843c44df27d0e181` and controller `d052a3f900931337533f1445ada19d08b4b0fa8a`. The rendering reference is egui `f60551cdf60e7111ddbdc6fe366177e2e9729f56`. Prior WPF evidence is archived in `25b449d94974dd2539d7200c5b3772c86bff72e1`.

## Shared projection and egui

The table projects zero-width underscore break opportunities from the shared core policy. UI Automation still reads the original cells. The editor template applies the shared horizontal inset once, accounting for the actual caret allowance on the native content margin. The footer viewport extends into the existing card inset while the action content retains its allocated width. The hit track and minimum thumb length use the shared scrollbar tokens. [Windows and Linux build logs](build/).

All 20 rebuilt egui scenes matched the pinned binary in full-frame RGB, dialog crop RGB, complete anchors and dimensions. Each binary ran the same ordered list at 1× with an isolated profile and render cache. The egui invocation was `--demo fleet --host windows --screenshots <dir> --only d-inbox-image,d-inbox-inputs,d-inbox-long,d-inbox-long@min,d-inbox-many,d-inbox-many28,d-inbox-many28@min,d-inbox-many@min,d-inbox-nested,d-inbox-table --offscreen --zoom 1` with `LP_NUM_THREADS=2`. Rust passed four WPF Inbox tests and two dialog UI tests. [Exact egui comparisons](egui/pixels.tsv).

## Windows

The paints and anchor sidecars come from the Arch capture queue and the dedicated Windows console session. The RGB comparison counts differing pixels in the entire frame and in the screen-space rectangle enclosing both cards. Geometry compares every available anchor component at a 1-DIP reporting threshold. The diagnostic separately examines the migration name's two baselines, the numeric glyph's thresholded pixel span, and the footer thumb paint and hit track. [Strict pixels](full-wpf/pixels.tsv) · [Anchor rows](full-wpf/geometry.tsv) · [Diagnostic rows](focused.tsv).

## Guarded native keyboard

The synthetic `d-inbox-edit-proof` fixture is the only addition to the scene catalog. It provides a repository, multiline notes, a disabled selector and a password control with the existing Later and reopen paths. The fixed plan uses known fixture/window/control IDs and synthetic input. The Windows worker verifies the foreground HWND/PID, preserves the clipboard, and returns boolean observations with no field or clipboard values. Deploy is never activated in either probe. [First native pass](native-edit-initial/) · [Final edit plan and traces](native-edit/) · [Final selector and validation traces](native-validation/) · [Trace hashes](native-sha256.txt).

## Replicas geometry

The numeric glyph is `[397,370,6,10]` in both renderers and themes by the diagnostic thresholds. Prior WPF was `[411,376,6,10]`. Final WPF plate `[384,361,481,32]` differs from egui by `[0,+2,+1,0]`. The WPF input presenter `[394,367,461,26]` differs from the egui edit response by `[-2,+2,+5,0]`. Four of the five extra DIPs in width are the native caret allowance on both sides of the text content. The measured native text origin is x396. The additional DIP of width follows the arranged plate.

The y difference is shared by the card top, heading and Environment above Replicas. Canary, Notify and the footer are 2 DIP above their corresponding egui anchors. The centered WPF card is 4 DIP shorter, and the vertical offset changes between Replicas and Canary. WPF already applies the shared 16-DIP caption line, 4-DIP label gap and 16-DIP group gap in this interval. The remaining vertical difference is in the form's measured layout.

## Focused paint checks

The table card is `[360,198,560,404]` in both renderers and themes. The final migration displays `0044_backfill_refresh_` above `tokens`; the second and third column starts remain in place. The previous WPF capture put `_to` on the first line. The dark first-line thresholded right edge moves from x539 to x526, equal to pinned. The light edge is x526 in WPF and x525 in egui. [VM and egui table crops](table-wrap/).

The native `d-inbox-many28@min` visual thumb is `[752,306,4,28]`, and the actual scrollbar hit track is `[748,306,12,72]`, exact in both themes. The prior WPF paint is farther left and shorter. Current paint has the same overall extent and center fill, with remaining rounded-corner antialiasing differences.

At 1280 × 800 the Many 28 thumb is `[912,406,4,28]` with hit track `[908,406,12,72]`, exact in both themes. The adjacent `d-inbox-many@min` and `d-inbox-long@min` cards match at 560 × 284 and 560 × 264. Neither renderer shows a footer scrollbar there.

The fixed Later and Reopen steps use the native UI Automation Invoke pattern on the verified controls. Text replacement, multiline Enter, Tab and copy use the keyboard. Password content is never inspected. The masked control's IsPassword flag and unchanged clipboard establish the observed secret behavior. Narrow screenshots establish geometry and paint. Native Tab and drag through a minimum-width footer are outside this run.

## Full matrix comparison

The VM returned PNGs and anchor sidecars with exit 0 for all 20 Inbox scene/theme runs in console session 2. Fourteen captures are 1280 × 800 and six are 960 × 600. All dimensions match pinned egui. Across each theme, 71/92 comparable visual bounds, 54/70 hit bounds and 48/68 text bounds fall within 1 DIP per component. The largest visual residual is the nested card's 8-DIP height difference. The largest hit residual is the 5-DIP editor width. The largest text residual is the 23.2-DIP height difference in the long action's anchor. The long release notice visibly wraps to two lines and includes Hold, Dismiss and Later in both themes. WPF has eight additional visual and 19 additional text bounds per theme.

The dark full-frame RGB residual is 81,567–99,473 pixels and the dialog-crop residual is 11,074–25,692. The light full-frame residual is 89,689–106,260 pixels and the crop residual is 11,391–25,802. Both comparisons include native rasterization differences, and the full-frame count also includes the broader shell. The focused results concern the migration table, editor glyph and footer track. The matrix retains the remaining region and text deltas. [All VM frames and sidecars](full-wpf/captures/) · [Job receipts](full-wpf/receipts/) · [Long action crops](long-action/).

Fleet startup returned both 1280 × 800 themes in session 2, exit 0 with empty stderr. Each frame includes titlebar, sidebar, transcript viewport and composer regions, with 63 anchors. [Fleet startup](startup/).

The final Inputs probe passed 16 assertions per theme in session 2. The foreground HWND matched throughout. Dialog Escape kept the request pending; Enter opened Environment, inner Escape restored its focus, and Up/Down reached the expected options. Selecting Staging cleared Deploy's “Choose an environment” status. Tab reached Replicas, Shift+Tab returned to Environment, and further keys reached the slider, readout, and toggle. The trace covers focus, selection and validation status. It does not assert the slider's value or the toggle's checked state.

The final edit job passed all 19 assertions per theme in session 2. Each verified foreground HWND was retained. Ctrl+A replaced Repository, keyboard Enter created two Notes lines, and the next Tab skipped the disabled selector and focused Token. The password UIA type and clipboard guard passed. After Later and reopen, Repository regained focus, both edited nonsecret values were intact, and the VM restored the original clipboard. The initial job also passed on the controller-matched renderer. The trace hashes cover the checked-in files; the original archive member hashes are recorded separately.
