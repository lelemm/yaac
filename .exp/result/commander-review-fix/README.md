# Commander review correction verification

The correction is `7f6a858c8bf3641421e2d49da3ad050c2d4e3342`, with exact parent `6c511390768e394db9a8790af88c40421faaa41d`. The Windows controller and renderer for the painted matrix and initial probes were built from the correction. The follow-up renderer `2672616d382645fe47a5b7d40fe5abf088aa1b85` adds the empty-query placeholder's UI Automation ID, and its package reuses the correction's Windows controller. [Build logs and package hashes](build/) · [Scene catalogue](scenes.json).

The fixtures ran on the serialized Arch Windows VM queue. The stale-query fixture is opt-in and starts with the Commander action selected in the filtered catalogue. The probes use the existing foreground HWND and PID guard.

The filtered WPF navigation tests passed 2/2, including `native_commander_preserves_input_mode_when_a_filtered_command_reopens`. It checks pointer and keyboard entry modes and the reopened root's literal empty query. The Linux egui build used default Cargo features and Cargo debug info disabled. Both builds used the shared target and guarded build lock. [Rust test log](build/linux.log).

All 20 existing Commander PNGs and anchor files are byte-identical to the pinned shipping egui `f60551cdf60e7111ddbdc6fe366177e2e9729f56` on the same Arch host. Both executables used the same ordered 1× offscreen command with isolated profiles. [Capture command](egui/render-egui.sh) · [Frame comparison](egui/egui-diff.tsv).

## Windows captures and paint

All 22 captures passed in dark and light with empty controller and renderer stderr. These include ten existing Commander scenes and the new filtered fixture. The 20 existing frames compare to the exact `6c511390` Commander archive. All 20 Windows anchor sidecars match the prior captures byte for byte.

Across the eight Windows frames with paint changes, every changed pixel is inside a shortcut caption. Fixtures 64, 64@hover and 64@keyboard change 70 RGB pixels per theme. Fixture 65 changes 35 RGB pixels per theme. The other twelve windows match in RGB. The Up and Down masks in the thread shortcuts extend from five to ten thresholded rows in both themes. They use the shared menu-caption symbols U+EAA1 and U+EA9A. [Full captures](wpf/) · [Paint and anchor deltas](wpf/wpf-diff.json) · [Arrow paint masks](wpf/arrow-paint.json).

Fork's hover and keyboard ring paint match the prior WPF build. The measured ring masks are identical to prior WPF, and the dominant focus ink matches egui in both themes. The existing egui-to-WPF mask difference remains eight pixels in dark and six in light. [Ring diagnostics](wpf/ring-paint.json).

## Guarded native keyboard

The opener probe passed in both themes. Ctrl+Space focused `commander.query`, Shift+F10 left that editor focused, and one Escape closed Commander and restored focus to the actual `composer.editor` in the same window. [Opener plan](opener.json) · [Opener traces](opener/).

The initial reopen probe restored the catalogue and retained query focus in both themes. The final renderer probe additionally observed the placeholder absent before Enter and visible afterward, with Fork restored and the same query editor focused. This independently checks the rendered empty-query state. All steps retained the launched foreground HWND. [Initial traces](reopen/) · [Placeholder plan](reopen-placeholder.json) · [Final traces](reopen-placeholder/).
