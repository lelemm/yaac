# WPF message source disclosure

The WPF renderer candidate is `58033641e078f1c6444f5772d44f923923babed8` on
base `78903c21d024f65c0e198d5b73f0805f668aab88`. The capture package helper
reused the compatible controller from `aa7369ba9189fc448574c5c63642c8dad546eaca`.
That controller and the candidate egui binary were built from the same Rust
source. The approved egui reference is the same-host artifact at
`210f355bb3342cb57857b21726229d8212385724` in the Round 3 runtime manifest.

## Paint

All ten WPF scenes passed in the [serial capture job](wpf/receipt.json), at
1280 × 800 in the dark and light themes. The screenshots use the same synthetic
prompt in every state. The unattributed fixture supplies the legacy history
control.

| Fixture | Caption observed |
| --- | --- |
| `source-hover` | 14:53 · Sent from workstation |
| `source-expanded` | 14:53 · Sent from workstation (egui) |
| `source-native-hover` | 14:53 |
| `source-native-expanded` | 14:53 · Sent outside YAAC (Codex) |
| `source-unattributed` | 14:53 |

WPF's native-hover and unattributed images are pixel-identical within each theme.
Against that control, every changed pixel in the other three cases is within
the reserved caption band. The user row anchor stays at `[380, 458, 799, 59]`
throughout. [Caption detail](caption-detail.png) · [Dark comparison](comparison-dark.png)
· [Light comparison](comparison-light.png).

The source hit rectangle follows the existing WPF bubble at
`[540, 458, 639, 43]`. Approved egui draws this short prompt at
`[980, 464, 200, 38]`. The wider WPF bubble is present in the unattributed
control. The two renderers also use different text geometry. The cross-renderer
measurements and captions are recorded independently of the WPF pixel checks.

## Same-host egui comparison

The existing `source-hover` and `source-expanded` cases matched the approved
binary in both themes. All four PNGs match byte-for-byte and by decoded pixels.
All four anchor and region sidecars match byte-for-byte.
[Comparison data](comparison.json) · [Runtime manifest](runtime-manifest.tsv).

## Native keyboard

The [native focus and activation run](native-discovery/receipt.json) passed
in dark and light for device and native prompt sources. UI Automation recorded
the collapsed caption at initial focus, the exact expanded caption after
Enter, the original caption after Space, and the expanded caption after a
second Enter. The source kept keyboard focus through the three activations.
Shift+Tab moved to the sidebar status control while the source remained expanded.
The [unattributed keyboard control](native-unattributed/receipt.json) passed in
both themes. UI Automation found the old prompt row and no source control. The checked captions and focus
are reproducible with [the trace checker](check-native.py).

The capture queue's generic plan verifies keyboard focus and visible UI Automation
state. It has no pointer or assistive Invoke step for P586. Drag, multiple-click
selection, link activation, right-click and Invoke therefore remain unverified
through native input.

## Transcript recycling

The [initial recycling trace](initial-recycling/receipt.json) from
`61e8667dc333ebd92f2bf3dc397425492ef9f2f7` found that the synthetic attribution
disappeared when a history jump reloaded the transcript. The original fixture
had populated only the controller's cached page. The candidate uses a demo
journal item update so the source is present in reloaded history.

The [final recycling run](native-recycle/receipt.json) passed in both themes.
Home and Enter on the Timeline moved to older history, where the prompt row
and source control were absent from UI Automation. End and Enter returned
to the same message and restored its source ID and collapsed hostname caption.
The adjacent unattributed row exposed no source control. Timeline keyboard
focus remained stable throughout. A separate [expanded-state run](native-expanded-recycle/receipt.json),
against `aa7369ba9189fc448574c5c63642c8dad546eaca`, opened the disclosure before the
same history jump. When the message returned, it recovered the expanded caption
with the sender platform in both paints.

## Ordinary Tab navigation

The [pre-navigation probe](initial-activation/receipt.json) on `aa7369ba`
confirmed focus and activation through UI Automation. Its ordinary Tab path
went from the existing **Expand turn work** action straight to the Timeline.
The WPF change gives visible qualifying bubbles their own stop after the
transcript's existing ListBox focus group.

The [scoped keyboard run](native-tab-scoped/receipt.json) passed for both source
types and both themes. Starting from the sidebar status, real Tab input moved
through **Expand turn work**, the source bubble and the Timeline.
Shift+Tab reversed the same sequence. Enter and Space toggled the shared
captions after the bubble received focus through Tab, and the expanded state
was still present when Shift+Tab returned to it. The renderer uses the existing
WPF navigation sequence on either side of the source stop.

The [unattributed Tab run](native-tab-unattributed/receipt.json) passed in both
themes. The same history row was present. Tab and Shift+Tab kept the work action
and Timeline adjacent, with no source stop. The final ten Windows PNGs and
anchor sidecars match the preceding paint run byte-for-byte.
