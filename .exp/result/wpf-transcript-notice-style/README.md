# Quiet transcript notices

The candidate is `8f988f95406a937ebf0b6c5bc4b304b19c0bcf4d`. The exact
WPF baseline is its parent `b8d9aa9cbf919bf47f40b8a98872151b9e58bd9d`.
The candidate used the official locked Rust and .NET package helper.
The serial VM queue captured 23, 76 and 77 in both themes for each package.
The baseline and candidate each returned six original PNG and anchor pairs.
The six egui reference frames use the exact candidate source, rebuilt for
Arch under the shared lock and rendered offscreen with the Windows demo
data, an isolated profile and zoom 1.

[Baseline package](baseline.sha256) · [Candidate package](candidate.sha256) ·
[egui executable SHA-256](egui.sha256) ·
[Baseline VM receipt](baseline/receipt.json) · [Candidate VM receipt](candidate/receipt.json).

## Visible notice states

| Fixture | Verified state |
| --- | --- |
| 23 | Standalone “staging reconnected · 3h 12m after it went offline” keeps its copy and drops the leading info glyph. |
| 76 | Collapsed subagent and background-command leads drop the glyph. Jump to bottom overlaps part of the background-command line in both WPF builds. The visible copy matches the reference. |
| 77 | The subagent and background-command leads are visible in WPF. The fixture anchors the first message and the expanded notice body is below the viewport in both WPF builds. The egui frame is also scrolled above the expanded notice. |

For the standalone and two report leads, the leading slot has 55
non-background pixels in baseline WPF and zero in candidate WPF and
egui. This holds in both themes. The candidate takes the shared UI
size 14, regular weight and secondary ink. The lead and detail payload
still use the same shared activity line and notice detail text.
[Dark crops](comparison-dark.png) · [Light crops](comparison-light.png) ·
[Leading-slot measurements](lead-slot-pixels.tsv).

The neighboring mesh activity row in 23 and Worked disclosure in 76
match the baseline RGB crops in both themes. Jump to bottom still shows
its caption and Ctrl+End. The quiet notice change retains the existing
disclosure button, accessibility name and tooltip, focus handling,
detail action and expansion path in source. The offscreen captures
verify the visible copy and states above. They leave the expanded notice
body and native keyboard activation unverified.
