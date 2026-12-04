# WPF attached message context

The [runtime manifest](runtime-manifest.tsv) records the exact base and candidate.
The Windows package used the guarded Arch build and isolated serial capture queue.
The egui reference and candidate ran on the same host with fictional Windows
demo data, isolated profiles, Lavapipe and zoom 1.

## Paint and display

The [Windows paint job](wpf/receipt.json) passed all four dark and light scenes.
The attached synthetic catalog sits below the typed message behind the muted
**Context** caption, without a border or chevron. Expanding it shows
**YAAC skill catalog** and its plain body in secondary text. The separate
context-only message remains a quiet **System reminder** line with no user
bubble and exposes its own body and section label when opened. Both shapes
use the same labels and sections as egui.

The attached disclosure measured 576 × 28 DIP in both renderers, inside a
600-DIP capped bubble. The standalone disclosure is a 28-DIP line. The
[measurements](measurements.json) preserve the native positions and verify a
continuous background at the outside edge of each disclosure. The renderers
retain different surrounding transcript spacing and line placement.

[Dark comparison](comparison-dark.png) · [Light comparison](comparison-light.png).

## Native behavior

The [guarded keyboard job](native/receipt.json) passed both themes. Shift+Tab
from Timeline reached the attached context, source disclosure and standalone
context. Tab returned through the same controls. Space opened the standalone
reminder, Enter opened the attached catalog and Space closed it. After the
catalog was reopened, a Timeline jump realized an older agent row and removed
both context controls and the source control. Returning to the newest message
restored its expanded context and expanded source caption.

The WPF projection keeps context sections outside the typed, pasted and
command parts used by **Copy message**. The native clipboard and physical
pointer paths were outside this keyboard probe. Android's existing message-part
projection stays intact.

## Egui controls

The existing `76` and `77` scenes match the exact same-host base pixel for pixel
with byte-identical anchor sidecars. The `source-hover` controls also have
identical anchor sidecars, and their only changed pixels are within the
existing animated sidebar spinner.
