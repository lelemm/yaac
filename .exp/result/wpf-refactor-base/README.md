# WPF refactor base verification

This archive verifies exact controller and renderer source `78903c21d024f65c0e198d5b73f0805f668aab88`. The standard Windows `--rust` package built on Arch with four Cargo jobs, the shared target and guarded build lock. The reusable Windows package is under `.wt/wpf-refactor-base-proof/dist/wpf-capture/78903c21d024f65c0e198d5b73f0805f668aab88`. [Build log and package hashes](build/) · [Fixture catalogue](scenes.json).

The comparison references are the exact verified Commander continuity package `ed0beb59e518d7e6cf2bcba066768d4c81bba770`, the integrated Inbox capture at `c9f41ad39035d92792330d9910ee85b08883d4bc`, and the Settings package `15226d11e679256f4ddcc60a8549f8a7f1bd6fbb`. The comparison uses absolute window coordinates and includes Commander controls and menu items, the Inbox dialog, and the Settings surface, including Rename Hub. [Reference anchors and job receipts](baseline/).

Both fleet starts exited 0 and captured 1280×800 frames with empty stderr in Windows console session 2. Both center pixels have alpha 255. [Startup receipt and frames](startup/).

The six-fixture Windows job passed in both themes. All 412 scoped anchor rectangles match their prior component capture exactly. The comparison includes 140 Commander, 68 Inbox and 204 Settings visual, hit and text rectangles, with zero DIP deltas and matching anchor presence. [Capture receipt](captures/receipt.json) · [Exact scoped deltas](wpf-diff.tsv).

The optional Commander native plans were deferred because the shared VM queue was occupied by other refactor jobs. [Queue decision](native-slot.txt).
