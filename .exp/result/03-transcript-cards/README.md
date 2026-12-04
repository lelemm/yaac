# Worker-origin headings and approval cards

The first code commit is `22382f33b88bb0266fbd8ac75c0786121cea11e3`. The follow-up is `de8c3b4765fee74cf7417196491c0df98e446022`. Windows used the Arch capture worker in interactive session 2. The follow-up package reused the first commit's Rust executable and rebuilt WPF.

## Linux egui regression check

The Arch run compared the component with shipping reference `f60551cdf60e7111ddbdc6fe366177e2e9729f56`. The pinned executable had SHA-256 `a4627ab75454d49991568005bf164b4b36a72e75f9154571ef012db284c97d10`. Both binaries used isolated profiles, the fleet demo, the Windows host preset, offscreen Vulkan software rendering and one pixel per DIP.

All 28 dark/light frames had identical dimensions, zero differing full-frame pixels and zero differing scoped-crop pixels. All 28 parsed anchors and regions documents were identical, covering 1,846 anchor IDs. The 14 scene IDs were `01`, `01@e-pane`, `01e`, `02`, `02@e-pane`, `02@compact`, `02@fit-tabs`, `03@from`, `04`, `04@e-pane`, `25`, `25@e-pane`, `feedback-960-request` and `feedback-960-pane`. The [pixel comparison](egui-candidate-pixels.tsv) and [scoped anchor comparison](egui-candidate-anchors.tsv) use the Arch render of the pinned executable. A separate [comparison to the supplied PNGs](egui-pinned-arch-pixels.tsv) records the small cross-host pixel differences.

The four frames from the new `feedback-720-request` and `feedback-720-pane` registrations rendered at 720×600. Both scene IDs were added in this component.

The initial Linux build command omitted the default hub feature and failed on existing hub references in `app.rs` and `wpf/dialogs.rs`. The verification used the warmed default-feature build with `CARGO_PROFILE_DEV_DEBUG=0` and four jobs.

## Windows capture

The corrected package uses the shared-controller build above. An intermediate C# build failed on approval scenes because its label was still owned by the button when it was added to the hint panel. The delivered commit detaches the label first. The corrected wide capture job `337c198b541f427b836eeef6827a0209` produced valid PNGs and anchors in both themes for `01`, `02`, `03@from`, `04` and `25`.

The [wide bounds](wpf-wide-anchors.tsv) use a ±2 DIP tolerance on each coordinate and dimension. The [pixel report](wpf-wide-pixels.tsv) gives full-frame, same-coordinate crop and translated crop counts. The rendered regions differ between WPF and egui even where their geometry agrees.

| Scene | Scope | WPF minus egui in both themes |
| --- | --- | --- |
| `01` | Primary approval plate | x unchanged, y −1 DIP, width −1 DIP, height equal at 288 DIP |
| `02` | Mirrored approval plate | x unchanged, y −1 DIP, width −1 DIP, height equal at 192 DIP |
| `03@from` | Sender link and actual logo above the task frame | Link x −0.25 DIP and y +2 DIP. Logo y +3 DIP absolute and −2 DIP relative to the row. The whole row starts 5 DIP lower and is 6 DIP taller. |
| `04` | Worker approval plate | Width and height equal, placement 16 DIP higher |
| `25` | Mirrored approval after the permission card | Width −1 DIP and height equal, placement 25 DIP higher. The preceding permission card is outside this refactor. |

The [primary approval crop](crop-01-dark.png) shows the inline command preview, fold control, explanation, warning and metadata before the decisions. The fold button's measured WPF hit box is 22 DIP narrower even though both show the shared fold caption. egui names this anchor with item ID `f5`, while WPF names it with request ID `r-fix`. The [mirrored approval crop](crop-02-dark.png) shows the worker name and Open action before the terminal title, visible command and Copy, the folder and actor caption, Allow once and Deny, and the explanation helper at the trailing edge. Its scoped card, matched origin and decision bounds are within tolerance. The [sender crop](crop-03@from-dark.png) shows the provider logo and From caption above the separate task frame. A separate expanded activity origin at `o4.from` in egui has no matched WPF anchor in `02`. These observations cover the owned approval and sender presentation, with the absolute placement and unmatched anchors recorded in the TSVs.

## Native Windows keyboard checks

The worker verified the foreground HWND and process before every key. The original component package passed both themes for [mirror origin navigation](windows/native-origin-smoke/receipt.json) and [sender navigation](windows/native-sender-smoke/receipt.json). The origin kept focus after Escape with the request still pending. Tab reached Open, Shift+Tab returned to the origin, and Enter opened the worker's own card and focused Allow. Space from the sender link opened the source conversation.

The corrected package passed [mirrored denial and focus restoration](windows/check-native-mirror-deny/receipt.json) in both themes. Tab moved from the origin through Open and Copy to Allow. Escape answered Deny, changed the card to Confirmed, removed the decisions and restored origin focus. A further Escape at the origin left that result in place.

Local `cargo test -p yaac-core --lib action_` passed five tests, including both shared action layout tests. All six `request_copies` integration tests passed.

The [960×600 split batch](windows/check-split/receipt.json) returned all ten frames for `01@e-pane`, `02@e-pane`, `04@e-pane`, `25@e-pane` and `feedback-960-pane`. The [split bounds](wpf-split-anchors.tsv) record 244 DIP for the mirrored `02@e-pane` and `feedback-960-pane` cards in both renderers, with WPF x −2 DIP, y +7 DIP and width −1 DIP. The [split crop](crop-02@e-pane-dark.png) shows the same helper move below the decision row. The renderers wrap `--drop-old` at different points. The primary `01@e-pane` card is clipped to a different portion of the transcript viewport. The direct worker card in `04@e-pane` keeps its 216 DIP height at y +13 DIP. WPF clips the mirror completely in `25@e-pane`. The egui reference exposes an 8 DIP sliver.

The [direct worker approval probe](windows/check-native-native-allow/receipt.json) also passed both themes. Tab moved from Allow to Deny, Shift+Tab returned to Allow, and Space confirmed the request and returned keyboard focus to the worker's transcript row.

The [compact batch](windows/check-compact/receipt.json) returned ten dark/light frames. In [the 720×600 pane crop](crop-feedback-720-pane-dark.png), the mirror keeps its 192 DIP height, with y +7 DIP and width −1 DIP. The compact 1000 DIP fixture is 6 DIP narrower and 15 DIP taller in WPF. The fitted tabs fixture is 9 DIP narrower and shows 9 DIP less of the card. The 720 and 960 request-budget views expose different slivers of the mirrored card below the permission row. The [compact bounds](wpf-compact-anchors.tsv) and [pixel counts](wpf-compact-pixels.tsv) record these differences.

The [primary approval probe](windows/check-native-primary-allow/receipt.json) passed both themes. Tab reached Allow for this thread, Shift+Tab returned to Allow once, and Enter confirmed the request and focused the primary transcript row.

The [raw menu selection probe](windows/check-native-raw-menu-selection/receipt.json) passed both themes. Shift+F10 exposed Show raw. Escape closed the menu and returned focus to the trigger. Enter on Show raw closed the menu, and reopening it observed Hide raw in both traces. The [first raw probe](windows/check-native-raw-menu/receipt.json) could not locate the details panel by UI Automation ID after Enter. The second probe verifies the action through the changed menu label and focus. The details panel remains unverified through UI Automation.

The [default fleet startup job](windows/check-startup/receipt.json) exited successfully and rendered PNGs in both themes. The final total is 30 named WPF captures with matching frame dimensions and valid anchors, plus two default fleet startup frames.

The [primary command controls probe](windows/check-native-primary-fold/receipt.json) passed both themes. Space expanded all six command lines, Enter folded them again, Tab reached Copy and Space produced Copied. Escape on Copy left the approval decisions intact. The probe observed the clipboard feedback label. Clipboard contents remain unverified.

The [Open button probe](windows/check-native-mirror-open/receipt.json) passed both themes on the corrected package. Space opened the worker's own card, exposed its decisions and removed the mirrored origin controls. The completed native checks comprise 16 successful theme/plan traces. The report also retains the first raw-panel assertion failure.
