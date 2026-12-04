# B05 breadcrumb copy and compact sender

WPF base `b8d9aa9cbf919bf47f40b8a98872151b9e58bd9d`. WPF and same-source
egui candidate `329fba0d3446383009ca28c31c7a00edc18e578f`. Approved egui
reference `210f355bb3342cb57857b21726229d8212385724`. [Runtime hashes](runtime.sha256).

## Fork breadcrumb

Both renderers take the prefix and the optional trailing caption from
`yaac_core::header`. In fixture `12` the WPF caption now reads “Forked from
Fix frame decoder · at turn 1 · handoff”. The WPF base comparison shows
605 changed pixels per theme, within [552, 57, 656, 68) and all in the
breadcrumb suffix. Anchor sidecars are byte-identical. The approved and
candidate egui renders of `12` and `03@from` have identical pixels and
anchors in both themes.

- [Dark comparison](captures/fork-dark.png)
- [Light comparison](captures/fork-light.png)
- [Capture receipts and raw anchor sidecars](sidecars)

## Compact sender

The named 720×600 fixture reuses the `03@from` pose. Both native renderer
captures show the complete sender, transcript, and composer. The related
agents dock becomes a floating pill. The sender's measured link and hit
rectangle is [144.237, 91, 238.97, 20] DIP in WPF and [144.25, 91,
238.97, 20] DIP in same-source egui. The WPF logo and text sit inside the
full link rectangle. The task-row height and activity rendering from the
earlier proof are outside this change.

- [WPF dark](captures/wpf-candidate-sender-dark.png) and [light](captures/wpf-candidate-sender-light.png)
- [egui dark](captures/egui-candidate-sender-dark.png) and [light](captures/egui-candidate-sender-light.png)
- [Raw measurements and pixel counts](measurements.json)

## Native keyboard at 720×600

Both themes passed independent Enter and Space runs. The fixed-size guard
verified a 720×600 DIP client at 96 DPI on the isolated guest. UI Automation
focused the sender, Shift+Tab moved focus to the orchestrator breadcrumb, and
Tab returned to the sender. Enter and Space each opened the orchestrator
transcript, with focus on the destination transcript and row `o5` present.

The first Enter attempt stopped at the foreground HWND check before sending
input. The operator found the capture desktop idle with Start closed. The
unchanged package and plan passed a single retry.

- [Enter](native/enter/receipt.json)
- [Space](native/space/receipt.json)
- [Earlier foreground guard result](native/enter-foreground-blocked/receipt.json)
