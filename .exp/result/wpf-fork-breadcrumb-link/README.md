# Fork breadcrumb interaction

Exact base `6c9e24df0fd73edaf949c3b4d50512f9a9660108`. Final WPF
`9bca5f8758070280714bb686dea2fc4fab0c782f`. The package reused the controller
from `c73640d38b916f8de0b2c0ca11a2a744bc6112f8` after the build helper
verified the unchanged Rust inputs. Same-source egui uses that Rust revision.
[Runtime hashes](runtime.sha256).

The egui source title uses a click-sense label with a hand cursor, primary ink,
and an underline on hover or keyboard focus. The following caption is a
selectable secondary label. Its leading dot gets the text cursor and belongs
to the caption's selection area. The caption does not navigate or enter
ordinary Tab order. The tracked fixture has no elision or tooltip.

The WPF source title preserves its native button and opens the source
thread. Its interaction draws an underline in the primary foreground
without a hover or focus fill. WPF renders the following caption as
unframed, read-only selectable text with an I-beam cursor and no Tab stop.
The caption and title keep the shared 16-DIP caption slot.

## Paint and hit testing

Fixture `12` uses the synthetic Forked from sentence. Fixed title-hover
and title-focus captures each add exactly one underline in both themes.
Relative to idle, WPF changes 97 pixels and egui changes 99. The dot-hover
case is pixel-identical to idle in each renderer. The approved copy reads
“Forked from Fix frame decoder · at turn 1 · handoff”.

At the dot's first-character position, the offscreen WPF layout hit test
reaches the read-only caption and never the title button. At the title's
center it reaches the button. The recorded control cursor is Hand for the
title and IBeam for the caption. Neither control declares a tooltip. The
Windows captures use the serial fixture queue. Paint states are fixed
fixture states and hit checks are offscreen visual hit tests. No physical
pointer movement or click was sent for this breadcrumb.

The compact sender fixture shows the full sender and composer in both
themes. WPF compact sender PNGs and sidecars are byte-identical between
the initial interaction package and the final caption-slot adjustment.

- [WPF dark](previews/wpf-dark.png) and [light](previews/wpf-light.png)
- [egui dark](previews/egui-dark.png) and [light](previews/egui-light.png)
- [Raw measurements](measurements.json) and [capture receipt](sidecars/wpf/receipt.json)

## Native keyboard

The dark and light Windows runs focused the fork source title. Tab left
the title without stopping at the selectable caption, and Shift+Tab
returned to the title. Enter opened the original “Fix frame decoder”
thread. The existing approval card's “Allow once” control received
focus after navigation. The probe sent no keys after entering that
thread.

The initial plan completed navigation, then failed its assertion because
it expected a raw transcript item ID for the destination card. The
final plan checks the rendered approval-card control and passed both
themes.

- [Final keyboard receipt and traces](native/final)
- [Initial assertion trace](native/initial-plan)
