# B05 worker task sender heading

Exact WPF base `78903c21d024f65c0e198d5b73f0805f668aab88`. Sender-line
source `b19c24b6329dfe79c44a90ff60396f11f134a070`. Combined source
`59612907889e378b95962bc19cd981eed08ae02d`. The combined package reuses the
sender-line controller after the build helper checks the Rust inputs.
The approved egui binary is exact `210f355bb3342cb57857b21726229d8212385724`
from the Round 3 runtime manifest on Arch. [Package hashes](package.sha256).

All WPF captures used the guarded serial Windows guest, the synthetic Fleet
profile and named dark/light cases. The sender-only package isolates the
transcript change from the window header change. The paired viewport data
then shows how the caption above the transcript affects the sender's
absolute position. Full-frame pixel counts, hashes, and geometry appear in
[comparison.jsonl](comparison.jsonl). The original capture paths in that
file are relative to this worktree. The [sidecars](sidecars) include anchor
JSON and capture receipts. The preview crops retain 1:1 pixels.

## Sender geometry

The values below apply to both themes. Rectangles are x, y, width, height in
DIP. The link's visual rectangle and hit rectangle are identical at each
stage.

| Rectangle | Approved egui | Exact WPF base | WPF sender only | Combined WPF |
| --- | --- | --- | --- | --- |
| Link outline and hit | [344.25, 91, 238.97, 20] | [344, 93, 239, 20] | [344.237, 96, 238.97, 20] | [344.237, 91, 238.97, 20] |
| Logo | [344.25, 94, 14, 14] | [344, 97, 14, 14] | [344.237, 99, 14, 14] | [344.237, 94, 14, 14] |
| Text | [362.25, 92.5, 220.97, 17] | [362, 95.1, 220.97, 16.8] | [362.237, 97.6, 220.97, 16.8] | [362.237, 92.6, 220.97, 16.8] |

The sender-only package uses a 26 DIP shared heading line, centers the
20 DIP link inside it and centers the logo and native text within the link.
Relative to the WPF task-row origin, the link now starts at +3, logo at +6,
and text at +4.6 DIP. The approved egui values are +3, +6, and +4.5 DIP.
Viewport position was y=93 in both the exact base and sender-only runs.
Rendering the preceding thread breadcrumb as a shared 16 DIP caption line
moves the viewport top to y=88 with its bottom at y=616. The link, logo
and text move up exactly 5 DIP with it.

The combined sender rectangle retains a horizontal difference of 0.0133 DIP.
The measured native text is 0.1 DIP lower and 0.2 DIP shorter. Logo
paint and native text rasterization differ between renderers. The entire
WPF task row is 88 DIP tall versus 76 DIP in egui. Other transcript and
shell differences remain outside this sender-heading measurement.

[Dark sender crops](previews/dark--03%40from.png) ·
[Light sender crops](previews/light--03%40from.png).

## Controls

- `02` and the unmarked transcript `100` are pixel- and anchor-identical to
  exact WPF base in both candidate packages and both themes.
- Fork breadcrumb `12` is identical to base in the sender-only package.
  The combined package moves the viewport top from 93 to 88 DIP. The viewport
  bottom stays y=616, the clipped handoff row retains its bottom at y=273,
  and all other transcript row anchors remain identical. The full-frame
  comparison changes 2,315 pixels in each theme. [Dark fork crops](previews/dark--12.png) ·
  [Light fork crops](previews/light--12.png).
- Same-host egui produced zero changed RGBA pixels and identical anchors
  for `03@from`, `02`, `100`, and `12` in both themes. The pinned egui
  captures for the first three scenes also match the Round 3 PNG and anchor
  bytes. Both binaries used Windows demo data, isolated profiles, zoom 1
  and Lavapipe.
- The timeline and breadcrumb overlap merits a combined retake of
  `feedback-960-compaction` and `feedback-1280-compaction` with #12.

## Native keyboard

Every `03@from` probe passed in both themes on the combined WPF package.
UI Automation focused the sender, Shift+Tab moved focus to the orchestrator
breadcrumb, and Tab returned to the sender. Enter and Space each opened the
orchestrator transcript in independent runs. The worker's sender left the
automation tree, the orchestrator's row `o5` appeared, and focus moved to
the destination transcript. The native worker verified the foreground
process before each key.

[Enter receipt](native/enter/receipt.json) ·
[Space receipt](native/space/receipt.json).
