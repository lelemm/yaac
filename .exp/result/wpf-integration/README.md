# WPF integration verification on Arch

Candidate renderer `02e2103f20c0c4112ff51494d6ce353d75b06e9d` used a controller built from `29c39fb45920b45590f875e63593da80589c4dd3`. The follow-up touches only C# layout. The unified Rust build completed on Arch. At 29c39fb4, .NET failed with CS0103 because the terminal refactor removed `TerminalDividerRow`, which Related agents still referenced. The follow-up measures the conversation around the overlaid grip. Its .NET publication succeeded with the verified cached Rust executable.

- Windows controller SHA-256 `713a5604428129d6f63759a1344088ee6478c90cd2905170e803cd9cbb6ca59e`
- Corrected WPF DLL SHA-256 `d8b873bb6000a9ba20d2a04e0dfd407544fc14ff3ec4304f88fe86aa9590bfb6`
- Integrated Linux egui executable SHA-256 `0b664f6c7c8681bd90626f03390f9a95f6166f59ec09e2dc4d70a16ca6db747b`
- Pinned f60551cd shipping Linux egui executable SHA-256 `a4627ab75454d49991568005bf164b4b36a72e75f9154571ef012db284c97d10`

The shared build lock serialized Windows and Linux builds. Renders used isolated demo profiles and the guarded Arch VM queue. The WPF fleet startup job `87998cd10d584aedb22b4ef851d73d83` produced valid dark and light PNGs with zero process exit codes. The legacy fleet job does not export anchors.

The Linux comparison rendered each listed scene in its own process, with both themes and zoom 1. All 20 pinned and unified frames are identical in dimensions, full-frame pixels, anchors and regions. Runner input scenes are in `scenes.txt`, measured results are in `egui-pinned.tsv`, and both raw sets are included.

WPF geometry uses absolute tolerance of 2 DIP per coordinate. The component source and individual comparisons are in `wpf-scoped.tsv`. Named WPF batches contain the VM receipts and raw frames. Native traces record the verified foreground HWND and focus, with client-area DIP captured before every resized-window key.

## Results

All 20 named WPF frames passed startup and returned PNG and anchors. All 1,224 scoped visual, hit, text and region rectangles agree exactly with the component references. The sample includes sidebar usage, Inbox, docked agents, 720 rail and pill, transcript cards, Providers, Skills editor, Window settings, side-pane diff, ordinary terminal split and full-chat terminal split. The corrected terminal agent pill geometry agrees in both placements and themes. The fleet startup job also passed in both themes.

In Inbox job `246aafdfa9574cca957cb93ec278a7c5`, Enter opened Environment on Staging, Escape restored Environment, and reopening and selecting Staging updated the field. Tab moved to Replicas and Shift+Tab returned to Environment. The probe ended at Environment.

In 720 shell job `1cfa37525f504f11a85a518f50a14aca`, the actual client was 720×600 DIP before every key. Tab moved from the usage footer to Settings, Shift+Tab went back, Enter opened usage, and Escape restored the footer. Space reopened usage, Enter opened the demo story menu, and Escape restored the footer again. Both native plans passed in dark and light.

The comparison is scoped to the recorded fixture anchors and keyboard steps. The component references carry their own renderer differences from egui. This integration check identified the initial build defect at 29c39fb4 and found no further regression within the verified sample at 02e2103f.
