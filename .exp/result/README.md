# WPF footer notice verification

The baseline is the isolated integration merge `843972d0b8f80246be418eb947d252cab336f333`, which contains approved notices commit `01f1dc510dbdfb601f98548ab466558278f2e4af`. The tested change is `3fc39335fffb43fd0750c084a87254a63f9951e7`. Its Windows Release controller SHA-256 is `b3bbf95a7970b10260b604659bf3942a2edecec52906d8ab874b9a3b5883048f`.

The paired fixture set is `notice-offline`, `notice-recovered`, `notice-result`, `notice-legacy-stop`, and `34` (WSL stopped), all rendered dark and light. The four notice poses are opt-in entries from `NOTICE_SCREENS`. The per-package catalog was extended from that declaration and passed to the authorized Arch capture queue. The default screenshot catalog is unaffected.

The reference is egui built from the exact integration baseline. The approved notices fixtures were introduced after the earlier shipping reference. Baseline and current egui use the same isolated offscreen invocation, `--demo fleet --host windows --zoom 1 --offscreen --only notice-offline,notice-recovered,notice-result,notice-legacy-stop,34`, on the same Arch renderer and driver.

## Behavior and copy

WPF reads the shared window notice projection, including notice lifetime, normalized text, and tone. The composer reads the shared connection notice and pending Start state. The visible composer now takes precedence over the floating Start card for its stopped WSL target. Both renderers use the same shared card eligibility filter. The Start and Dismiss action copy is from the shared descriptors.

The offline and recovered poses emit the same synthetic target notifications used in the controller test. The offline footer says **Target staging is offline. Reconnecting…**. The recovered footer clears. The action result image shows **Permission denied for /srv/Builds/YAAC.log**, with the path spelling retained. Separately, the correlated synthetic rename refusal is preserved after the target reconnects, with message **Could not rename the thread on devBox: devBox is not connected**. Those are two distinct checks.

The legacy Stop image intentionally injects the old lowercase **no active turn to interrupt** output as a rendering control. A separate synthetic core test sends an actual interrupt request through the client and answers its pending request with both a turn mismatch and an old-peer no-active-turn error. Both benign races leave no notice. A policy refusal on the same request path remains visible. The test exercises request handling independently of the injected legacy image.

On a stopped WSL composer the visible copy is **The Ubuntu distro is not running.** and **Start it**. The baseline WPF image has two Start actions. Final WPF supplies one in the visible composer. The synthetic pending-start test sends Start, checks the floating projection stays empty while the composer action is disabled, and applies a demo connection update. The existing shared test also sends a late Stopped report while pending and checks that the floating card stays suppressed. Neither synthetic run boots a real distro.

## Comparison methodology

The crop sheets place egui, baseline WPF, and final WPF from top to bottom. Their common footer crop is x=280 through the right edge and y=620 through the bottom. The pixel table counts changed RGBA pixels in that crop and the full frame. Full-frame counts include unrelated transcript differences. Anchor errors use maximum absolute `[x, y, width, height]` component difference in DIP. Use 1 DIP for hit and visual bounds and 2 DIP for text. WPF baseline capture lacks the notice-specific anchors introduced in this change.

The center strip and its overlap with composer controls are existing WPF layout differences. This scope verifies notice behavior and removes the duplicate Start card. The reserved bottom-band refactor is tracked separately.

## Measured results

All ten egui pairs kept the same 1280×800 dimensions, every RGBA pixel, all regions, and all anchors. The ten WPF baseline and ten final fixtures exited successfully with usable PNGs and JSON anchors. The final WPF frames are effectively opaque. All 12 shared notice tests and both targeted WPF projection tests passed.

| Notice | egui bounds | Final WPF bounds |
| --- | --- | --- |
| Offline | [608, 736, 343.5, 56] | [502, 773, 276, 22] |
| Action result | [601, 736, 358.44, 56] | [494, 773, 291, 22] |
| Legacy Stop control | [654, 736, 251.59, 56] | [546, 773, 188, 22] |

The three notice surfaces and their dismiss hit/visual bounds exceed tolerance in each theme. The offline WPF strip intersects the Effort button by 82×15 DIP, Speed by 28×15 DIP, Mode by 75×15 DIP, Model by 1×17 DIP, and the context label by 57×5 DIP. The result strip overlaps the same Effort, Speed, and Mode areas. Its overlap is 9×17 DIP on Model and 64×5 DIP on the context label. See `composer-overlap.tsv` and the painted crop sheets. The WPF strip uses tone-colored text and a small dismissal affordance. The egui raised card uses a tone icon and neutral text.

In fixture 34, the final WPF composer Start hit box is [380, 757, 57, 28] in both themes and the floating card is absent. The egui fixture draws the warning and Start on one line, so composer layout remains visibly different. The fixed footer region's WPF-vs-egui changed-pixel counts fell from 19,026 to 2,319 dark and from 19,023 to 2,318 light. The other four fixtures have the same WPF pixels before and after this scoped behavior change.

## Guarded native Start

Job `16a6f2ed0583414699c761b0826b889b` passed in dark and light in dedicated VM session 2. Each initial UIA snapshot focused the actual **Start it** composer button and showed an empty floating-card and window-notice state. Enter was sent only to the matching foreground HWND and PID. Both final UIA snapshots show the composer Start button, floating Start action, and global window notice absent. The demo responds to the Start request with a synthetic WSL connection update. Pending behavior is covered by the correlated descriptor and core tests.
