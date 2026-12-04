# WPF transcript timeline

Transport `c7044fd6f8611fa4ec7f00e4b29a93156982e600` has code base `29c39fb45920b45590f875e63593da80589c4dd3`. The implementation is in `dfc29c6559eb792be9cde6017e67d7b5ec27a821` `2e91ac5699636e0745178a92d52888860973aa37`, `fc62fdeb6e3566e9abb971aaa429d3052aaf26fd` and `409ddec7070ba181d22d90fe197ebff49659e1c0`.

## Build and egui control

The Windows build used the Arch capture runbook and the integration compile fix `02e2103f20c0c4112ff51494d6ce353d75b06e9d` in a detached packaging commit. The first Windows controller was `0143522bbe3754871b7eda46071bb3cf16b1d6ca`. The matrix and full keyboard package `18a9c78c63a5b1d44f623078d6c2976a8ac423c7` reused that controller and published the C# follow-up. The final Windows capture package and controller were `fbe2a5ac8485b2af6aa1fd2136b452b2b5e66e64`. The Linux candidate used default Cargo features and `CARGO_PROFILE_DEV_DEBUG=0 cargo build --locked -p yaac-app --bin yaac`. Builds used the shared target, four Cargo jobs and the serialized build lock.

The pinned egui binary has SHA-256 `a4627ab75454d49991568005bf164b4b36a72e75f9154571ef012db284c97d10`. [The render commands](render-egui.sh) ran on it and the Linux candidate with identical flags, scene groups and isolated profiles. The default fixture run uses a 1280×800 viewport. The F11 run uses 1280×900. The PNGs and anchor JSON matched byte for byte for all 15 scenes in both themes. [Recorded hashes](egui-unchanged.sha256).

## Native behavior

- Dark and light fixture 100 rendered with clean controller and renderer stderr in the [first package](startup/receipt.json).
- Both themes passed the [ten-step guarded keyboard plan](timeline-keys.json) with real foreground HWND/PID verification in the [keyboard package](keys/receipt.json). Home selected the original parser prompt, Down selected the next prompt, Up returned, Space opened its chooser, and Escape closed it and restored the rail's focus. Enter jumped into earlier history and exposed “Latest messages”. End selected the newest prompt and Enter returned to the latest history. Shift+Tab followed by Tab returned focus to the rail.
- Both themes passed the [guarded narrow plan](narrow-keys.json) with 720×600 DIP measured before each key. Tab and Shift+Tab moved between the footer controls without a timeline cell in the [empty-rail scene](narrow-keys/receipt.json).
- The [primary fixture matrix](primary/receipt.json) and [compact, split and F11 matrix](variants/receipt.json) passed in both themes. The narrow chat, narrow browser split and three F11 spawn fixtures have no rail in either renderer. The spawn fixtures exercise the visibility threshold with a short transcript.

- The [final dark chooser probe](group-keys/receipt.json) selected the oldest prompt with Space and Enter, restored focus to the rail and exposed “Latest messages”.

## Geometry

Rectangles and deltas are in DIPs, in x, y, width and height order. Deltas use WPF minus egui. Strict placement uses the window origin. The viewport-relative diagnostic subtracts each renderer's transcript origin.

| Both themes | Strict comparison | Viewport-relative comparison |
| --- | --- | --- |
| Fixture 100 | The rail, all nine 32×32 cells and the hover plate are 68 DIP right of egui. Width, height and y match. | The rail, cells and hover plate match exactly. |
| Fixture 100 group | The 280×160 chooser and its four 272×32 rows are 68 DIP right of egui. | The chooser, header and row hit rectangles match exactly. |
| Fixture 100 at compact width | The rail and cells are 24 DIP right of egui. | Rail and cell bounds match exactly. |
| Fixture 100 in the split pane | The rail starts in the same place and is 8 DIP taller. | The measured viewport gives eight cells in WPF and seven in egui. Both use the same layout at their measured heights. |
| F11 compaction | The rail begins 5 DIP lower and is 5 DIP shorter. The grouped 32×32 cell is 3 DIP lower. Both 5×3 hollow marks are 2.5 DIP lower and have no individual hit. | The rail origin matches. The cell is 2 DIP higher and both marks are 2.5 DIP higher because of the shorter viewport. |

[Compact, split and empty-rail anchor deltas](variant-geometry.tsv).

The fixture 100 egui screenshot uses the scripted middle-of-history pose. The WPF capture shows the latest viewport, so the set of lit marks differs. The native probes cover moving between earlier history and the latest viewport.

[Final hover and chooser captures](final/receipt.json) · [Fixture 100 and chooser deltas](final-geometry.tsv) · [Keyboard pose and compaction deltas](primary-geometry.tsv).
