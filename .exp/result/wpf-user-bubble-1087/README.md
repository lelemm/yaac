# WPF user bubble sizing

Candidate `4ee19be640637360f412877c2d534174f4e70d30` is based on
`b8d9aa9cbf919bf47f40b8a98872151b9e58bd9d`. The candidate Windows controller and
renderer were built with the guarded package helper. The base and candidate egui
controls ran on the same Arch host with isolated synthetic Windows profiles,
Lavapipe and zoom 1. [Runtime manifest](runtime-manifest.tsv).

The two renderers share the typed-message width measurement and the bubble's
cap, padding and radius. WPF keeps the existing selectable document. The
read-only user bubble supplies the shared padding after WPF attaches its
rich-text template, where the framework otherwise adds caret space.
[WPF RichTextBox implementation](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/RichTextBox.cs).

The [candidate paint batch](wpf-candidate/receipt.json) passed six Windows
captures. In the shared `user-bubbles` fixture, the short phrase appears on one
line in a 128 × 38 px bubble in each renderer and theme. The longer one-line
message measures 425 px wide. The wrapped paragraph, fenced code, and attached
file each reach the same 600 px cap. All five right edges coincide in that
fixture. The center of the short bubble's straight top edge has precisely the
same RGB as its interior in each renderer and theme.

[Dark comparison](bubble-comparison-dark.png) · [Light comparison](bubble-comparison-light.png)
· [Raw measurements and control comparisons](comparison.json).

The standalone `source-hover` bubble changed from 639 × 43 px to 200 × 38 px
in WPF, with the hover caption still present. The existing non-user
`03@from` capture matches the combined WPF base in PNG bytes and anchors in
both themes. The same-host egui `03@from` controls are also unchanged.
The egui `source-hover` control retains identical anchors and transcript pixels.
Its decoded pixel differences are confined to the 12 × 12 animated sidebar
spinner. The captures retain native typography, attachment-chip and transcript
spacing differences.

The [final native input run](native/receipt.json) passed in both themes.
Real Tab and Shift+Tab traversed the old work action, source bubble and
Timeline in both directions. Enter and Space still toggled the shared
caption. A Timeline jump recycled the user prompt out of view and realized
the older agent row. Returning to the newest prompt restored the expanded
source caption and removed that older row. The interactive synthetic window
uses the same controller frame and font initialization as ordinary WPF.
No live hub was attached.

The guarded keyboard run covers activation and recycling. Pointer selection
and copying, context menu actions, link clicks, and assistive Invoke were
kept on the existing WPF controls and lack a native-input replay in this run.
