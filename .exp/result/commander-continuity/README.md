# Commander continuity verification

This archive verifies final source `ed0beb59e518d7e6cf2bcba066768d4c81bba770` in an isolated Arch worktree. It retains verification of its predecessor `b48015bc8f2732198a4ad71313f13706945346dd`. The Windows controller and initial painted package came from its exact parent `763b4211a0d36e93a47d9907514687f6ec835f2f` via the standard `--rust` runbook. The b480 package reused that controller for the C# acknowledgement fix. Linux built with default Cargo features and debug info disabled. Builds used four Cargo jobs, the shared target and guarded build lock. The Windows tests ran on the serialized VM harness. [Build and package provenance](build/) · [Scene catalogue](scenes.json).

The prior review evidence is `fc3fc4d8caa87cafbbb41de5241b3638085fb3da`. It compared the painted Windows matrix at `7f6a858c8bf3641421e2d49da3ad050c2d4e3342` and verified the empty-query placeholder using the follow-up renderer at `2672616d382645fe47a5b7d40fe5abf088aa1b85`. Those same painted frames serve as the Windows baseline for this verification.

The filtered WPF navigation suite passed 4/4, which covers the latest unrendered query, stale-request handling, pointer cursor restoration after Back and the existing scope checks. [Rust test and build log](build/linux.log).

All 20 existing Commander PNGs and their anchor files match the pinned shipping egui `f60551cdf60e7111ddbdc6fe366177e2e9729f56` byte for byte. The same Arch host rendered both with the same scene order, isolated profiles and 1× offscreen settings. [egui comparison](egui/egui-diff.tsv).

## Painted Windows coverage

The `763b4211` package passed all 24 captures with empty stderr. The 20 existing scene/theme PNGs are byte-identical to the first reviewer archive, and every anchor JSON document matches exactly. The four new opt-in frames record the initial typed and pointer fixtures in both themes. [Raw Windows captures](wpf/) · [Per-frame equality](wpf/matrix-equality.json) · [Paint and anchor comparison](wpf/wpf-diff.json).

The `b48015bc` retake passed both themes for 64@keyboard and both opt-in fixtures. Its six PNGs and six anchor sidecars are byte-identical to the corresponding `763b4211` captures. [Final retake receipt](wpf/final-retake/receipt.json) · [Retake equality](wpf/final-retake-equality.json).

## Final ed0 build

The final candidate moves initial Commander entry selection into the shared view. Clearing a submenu query selects its current enabled item. It also tracks activation input separately from the cursor mode restored on Back. The final Windows controller and renderer were both built from exact ed0 using the standard `--rust` runbook. [Final package hashes and build log](ed0/build/).

The capture owner deployed native worker protocol 2 in console session 2 at 2026-12-04T17:14:57.1309877Z. The [harness hashes](ed0/native-harness.sha256) include the deployed script sources and the two fixed fixture plans.

All five final WPF navigation tests passed. The added cleared-query test enters the current Theme choice and leaves Dark selected. The pointer-restoration test covers both activation input modes with the same stored pointer cursor. [Final test log](ed0/build/linux.log).

The final Linux build rendered all 20 original Commander frames and anchor sidecars byte-identically to shipping egui with the same Arch host, command, scene list, zoom and isolated profile settings. [Final egui comparison](ed0/egui/egui-diff.tsv).

The two paired native probes passed on both predecessor packages. Their [763b traces](native-763b/) and [b480 traces](native-b480/) are retained alongside the final verification.

The final eight painted Windows captures passed with empty stderr. Both themes of 64@keyboard, 66 and the two opt-ins match the 763b captures byte for byte in both PNG and anchor sidecar. [Final Windows receipt](ed0/wpf/final-retake/receipt.json) · [Exact paint and anchor comparison](ed0/wpf/final-retake-equality.json).

The final native probes both passed in dark and light under the exact foreground HWND and renderer PID guard.

- The fixed Type+Enter batch started with an empty query and no Recent header. It ran the Commander action, restored the empty focused query, showed the placeholder and Fork, and added Recent. [Type+Enter traces](ed0/native/commander-type-enter-proof/).
- The pointer proof measured the Model keyboard ring before clicking the verified selected Model row. Its submenu opened. Escape returned to the selected Model row at the root with query focus retained and the keyboard ring absent. The selected-row predicate is part of both bounded paint measurements. [Pointer-back traces](ed0/native/commander-pointer-back-proof/).
