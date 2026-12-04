# Keyboard focus for caption and rail actions

Baseline `8ee3fd79dbf454ffe3977863ff8351d26ffe7f83` contains the
expanded sidebar fix. Candidate `3704a8e29dc0e54b5a5d2e47d2a05463af2f9d83`
reuses the same opt-in template for the 13 direct consumers of
`CaptionButton`. The baseline package uses the official Rust and .NET
build. The candidate uses .NET and that same verified controller.
[Baseline package hashes](baseline.sha256) · [Candidate package hashes](candidate.sha256).

The direct consumers are the rail Expand, Search, New, Back, Forward,
Agents and Settings buttons, plus caption update, Agents, Add pane,
Minimize, Maximize and Close. Their handlers, content and window-chrome
hit testing are preserved. History context menus, the caption Add pane
menu and the compact Agents card use actual menu/card visibility for
open paint. The generic implicit Button style and expanded sidebar
template were checked for structural equality.

The template test compares the old generic 12% focus overlay with the
candidate's transparent plate on retained pointer-origin focus. The
keyboard-only focus adorner resolves shared dark/light ink. Hover uses
`#242830` / `#ECEEF1` and press/open uses `#303540` / `#DDE1E7`.
Disabled actions use shared unavailable ink. This is a static test
of template state and palette projection. Native keyboard and offscreen
captures check the behaviors described below. The owner will verify
physical click styling manually.
[Test](template-states.py) · [Results](template-states.json).

## Offscreen comparison

The four fixtures exercise the full-width collapsed strip (`35`), the
720 × 600 rail (`narrow-720x600-chat`), an open compact Agents card
(`02@compact-open`) and the narrow update/chrome controls
(`narrow-720-update`). The candidate and baseline used identical
controller and fixture-catalogue bytes. The pinned Linux egui captures
were produced on Arch with isolated profiles and Lavapipe using approved
main `210f355bb3342cb57857b21726229d8212385724`. They are reference
controls from an earlier source revision. The patch has no Rust changes.
[Baseline WPF](baseline/) · [Candidate WPF](candidate/) · [Pinned egui](egui-pinned/).

The crop grids show baseline WPF, candidate WPF and pinned egui from left
to right. Rows follow the fixture-specific control order listed at the
top of the comparison script. A blank slot indicates a missing anchor.
The source PNGs and sidecars are kept as returned.
[Comparison script](compare.py) · [Measurements](comparison.json) · [Crops](crops/).

All 16 WPF frame/anchor pairs passed the VM capture checks. Each of the
eight baseline/candidate comparisons has the same captured dimensions
and exact equality for the sampled anchors. RGB changes are confined to
the intentionally updated disabled history glyphs.

| Fixture | Dark changed pixels | Light changed pixels | Region |
| --- | ---: | ---: | --- |
| `35` | 84 | 100 | Disabled Back and Forward |
| `narrow-720x600-chat` | 84 | 100 | Disabled Back and Forward |
| `02@compact-open` | 0 | 0 | Entire frame unchanged |
| `narrow-720-update` | 42 | 50 | Disabled Forward |

The `02@compact-open` WPF frames show the Agents trigger. Both WPF
revisions omit the seeded card visible in egui. These frames verify
unchanged trigger paint and the existing fixture limitation. Open and
close handling for this card is covered by source and template review.

| VM capture | Receipt |
| --- | --- |
| Baseline rail | [adb86c5de0704283bff5866a297a0a9e](baseline/rail/receipt.json) |
| Baseline caption | [540025cb2c3146e08bf57d576b4ec468](baseline/caption/receipt.json) |
| Candidate rail | [f10aca5122c64178b9e165c2ed2f27d0](candidate/rail/receipt.json) |
| Candidate caption | [a69cb56244f74545a6608275ae821aab](candidate/caption/receipt.json) |

## Guarded Windows keyboard checks

At a measured 720 × 600 DIP, Tab moved from Expand sidebar to Search
threads and Shift+Tab returned to Expand. Enter opened the drawer and
focused Collapse sidebar. Escape closed it and restored Expand focus.
Both themes passed with the same foreground renderer HWND throughout
each run. The history arrows were disabled in both static rail
fixtures. This probe verifies keyboard navigation through the same
template and the drawer focus handoff.
[Rail plan](rail-plan.json) · [Rail receipt 5a08ccd2c0324ba2ae9f456fd3dcb831](rail-native/receipt.json).

Enter opened the actual Add pane menu and moved focus to its surface.
Escape closed it and returned focus to Add pane in both themes. Each
step used the matching foreground HWND and process guard. No menu
action was selected.
[Caption plan](caption-plan.json) · [Caption receipt 493d75f154e84142ae9bd8e0f30c81d4](caption-native/receipt.json).

The keyboard probes record focus and menu behavior. The test of
keyboard focus ring paint comes from the WPF template and its
resolved palette. Physical click styling remains an owner manual check.
