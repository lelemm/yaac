# Sidebar history header state

Base source `6c9e24df0fd73edaf949c3b4d50512f9a9660108`. The opt-in
demo and stable accessibility IDs are at
`e66fec70b300025bb14bbdd2bda03d492d139652`. It seeds a history long
enough that Back remains enabled after a genuine click. The fixture
contains only demo navigation. The candidate change is
`40653adc9d94f2c9f3468167ee3349a01b1450d1`. Both WPF stages use the
same fixture controller and fixture catalogue.

Previously, the generic quiet button template drew a 12% text-color
overlay in any keyboard focus state, which includes focus assigned
after a mouse click. The sidebar header now keeps focus on the actual
button and uses the WPF keyboard-focus adorner. Its fill follows the
shared hover, press and menu-open colors. Disabled icon ink is
unavailable. The visual state is local to the sidebar header, including
Back, Forward, collapse, sort/group and New. Composer and sidebar row
styles keep their own templates.

[Baseline package SHA-256](baseline.sha256) ·
[Candidate package SHA-256](candidate.sha256) · [egui SHA-256](egui.sha256).

## Template state regression test

The static test reads the actual baseline and candidate XAML. With
keyboard focus retained after pointer input and the pointer away, the
baseline applies the 12% overlay and the candidate's plate stays
transparent. The hover projection resolves to `#242830` dark and
`#ECEEF1` light with primary ink. Press and menu-open use the shared
pressed colors. The keyboard-only focus adorner binds the shared
`#C9CED6` dark and `#3A4050` light outlines. The test verifies that the
template adds no focusability or tab-stop overrides. It checks resource
selection and leaves actual keyboard interaction to the VM trace.
[Test](template-states.py) · [Results](template-states.json).

## Guarded pointer limitation

The physical pointer proof used the dedicated demo-only lane. Job
`2fc591d9ba5444848f1640da39190c53` stopped at the foreground guard.
Job `fa7dc958f3bb422da59c53ce93c48dc2` passed foreground activation in
both themes, then stopped when the fixed UI Automation element could
not be verified at its center. Neither attempt recorded a verified
Back click, hover predicate or post-click PNG. Further pointer runs were
stopped at the coordinator's direction. Physical post-click clearing
and hover paint are unverified.
[Foreground stop](baseline-activation-blocked/receipt.json) ·
[Point guard stop](baseline-pointer/receipt.json).

## Offscreen controls

Baseline job `1ac2d3d527f14b7caf32a3f91891b0bc` and candidate job
`9f6d1fdccf454cbbad24b9beb7f96eec` each returned six frames and their
original anchor sidecars. The exact-source egui render used the same
opt-in demo plus 31 and 36, in both themes. The history fixture and 36
show idle Back without a fill in both renderers. In 31 egui opens its
history list as part of fixture setup, while both Windows packages
remain at the header. The Windows controls retain their IDs, copy and
visible layout, including New, collapse, sort and group. Existing
Windows history-menu behavior is covered by the guarded native check.
[Dark controls](header-controls-dark.png) · [Light controls](header-controls-light.png) ·
[Static measurements](static-measurements.json).

## Native keyboard

Job `9f94ae7098f14f1aa0f4bfb2a2822e4a` passed in both themes with the
verified renderer window foreground for every key. Tab from Collapse
entered Back. Shift+F10 moved focus off Back and Escape returned it.
Shift+Tab moved backward through Collapse and New, then Tab traversed
them forward to Back. The trace checks focus and order. It does not
provide a live image of the keyboard focus ring or history menu.
[Plan](keyboard-plan.json) · [Native receipt](keyboard/receipt.json).
