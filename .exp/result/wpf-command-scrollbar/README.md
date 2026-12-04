# Command and transcript scrollbar proof

Candidate `a22852d7aff22f9cb3e17f0b49b16664702ecbd6` is built with
the official Arch Rust and .NET helper. The pre-change source baseline is
`2a94434b6796a4c9d707bed554369b94514b5cf8`. Both new overflow fixtures
are candidate-only and contain eight demo commands. Candidate egui was
built from the exact same commit under the shared lock and rendered
offscreen on Arch with Windows demo data, zoom 1 and isolated profiles.
The older pinned controls are round-3 WPF `2d96f0b1` and approved-main
egui `210f355b` for the existing transcript scenes. The approved-main
egui executable additionally rendered the original single-command fixture.

[Candidate package hashes](package.sha256) · [Exact baseline package hashes](baseline-package.sha256) ·
[Candidate egui executable hash](egui.sha256).

## Reserved gutter and pane edge

The two candidate overflow scenes returned valid frames in both themes.
Visible Logs and Stop labels are intact. All eight Stop hit rectangles
end at the start of the scrollbar gutter, with no intersection. At the
initial position, three rows are fully visible in each case. The gutters
measure 12 DIP, at x=1168–1180 in the 1280-wide frame and x=644–656 in the
720-wide frame. Resting thumbs measure 4 DIP and the solid centers sample
`#5F646D` dark and `#A5AAB2` light, consistent with 55% secondary ink
over the respective surface. The candidate transcript track uses the
last 12 DIP of the chat pane at x=1268–1280 for 100 and x=708–720 in the
overflowing 720 chat. The right edges equal the chat surface edge.
The rounded rest, hover and drag radii map to half the shared 4, 6 and
8 DIP widths in source. These captures exercise resting paint.

[Measurements and raw frame paths](measurements.json) ·
[Command overflow receipt](wpf/overflow/receipt.json) ·
[Transcript receipt](wpf/transcript/receipt.json).

The exact-source egui transcript uses the same 12 DIP pane-edge track
and the same solid resting colors in 100 and 720 chat. The command
overflow comparison shows three complete rows in WPF, fewer complete
rows in egui, and no visible idle command thumb in the egui frames.
The egui controls 100, 720 chat and the original one-command fixture
produce six PNGs identical to approved main. No Logs or Stop action
was invoked. [Dark command comparison](command-comparison-dark.png) ·
[Light command comparison](command-comparison-light.png).

## Timeline navigation

Guarded VM job `b80f17717121419c98f2f1668d94652c` passed both themes
in fixture 100. End selected “Merge it when CI is green.”, Up selected
“Check the benchmark again after the rebase.”, and Down returned to the
last prompt. Enter moved the viewport to that prompt, with the native
UI Automation trace showing `pl31-u` enter the tree and `pl17-u` leave
it. Timeline focus and the guarded foreground window stayed stable.
The existing pixel/recycling panel declarations and range realization
code remain in place. This verifies live jumps and continuity within
the fixture. It does not benchmark virtualization performance.
[Plan](timeline-plan.json) · [Receipt](timeline-native/receipt.json).

## Exact pre-change controls

Job `b0497245bf78461e8177c106f69b65d1` captured the original 100,
720 chat and one-command scenes in both themes. At 1280 the old
17 DIP transcript track ended at x=1212 and the new 12 DIP track ends
at x=1280. At 720 the old track ended at x=688 and the new track ends
at x=720. The composer editor, timeline bounds where present, visible
transcript row IDs and shared row left edges match the exact parent.
The single-command scene preserves Logs and Stop and needs no command
scrollbar. No scoped layout or navigation regression was observed.
[Exact baseline receipt](exact-baseline/receipt.json) ·
[Control comparison](control-comparison.json).

[Dark transcript edge crops](transcript-comparison-dark.png) ·
[Light transcript edge crops](transcript-comparison-light.png).
