# Sidebar group headers and adjoining rows

The integration base is `6c9e24df0fd73edaf949c3b4d50512f9a9660108` and the tested source is `4f1333a649e8cd4fa42576228864fbbdb6e54aa5`. All captures use the fleet demo. WPF captures and keyboard input use the dedicated serial Windows VM worker. The two egui builds use the same Arch renderer, isolated profiles, zoom 1, and the same Windows-host offscreen invocation.

The initial WPF package at `edbae55b8f1d8fd35416c4072a6a26da2b8cdfb6` exposed two defects. The stock WPF Button minimum expanded the new 24-DIP dots to 28 DIP. The native focus trace stayed on the discovery eye after activation while its accessible name kept saying “Show 10 discovered sessions”. The Rust bridge had omitted the already-implemented `section.discovered` and `section.showOlder` cases from its action dispatcher. The final candidate sets the shared hit size and dispatches both actions through their existing guards. The initial and final native plans and receipts are retained.

## Group header

`discovery`, `discovery@more`, and `discovery@focus` pair the Portal API group at rest, under its header hover, and with keyboard focus on the discovery eye. The captures use the existing deterministic states. The native trace separately verifies the title, eye, and dots in tab order, Shift+F10 from the eye, Enter and Space on the dots, Escape to the initiating control, direct eye disclosure, menu-based eye disclosure, and the group title's own collapse and expand action.

The shared header descriptor keeps the discovery eye and number in place when the trailing target text is replaced by the dots. The header's group count is shown when folded. The eye's session count is the count eligible for disclosure. The disclosure and context menu use the same group model and action list they use from right-click.

## Adjoining rows

The shared sidebar row projection supplies the harness caption and provider identity. A named instance supplies the caption when it has one, and the provider kind supplies the caption for the default instance. Shipping egui source `7cb2b28abee013b6249319286e0601227a516f2f` drew only the provider glyph from its shared Provider item. The approved sidebar caption is a scoped visual addition to egui and WPF. The agent dock continues to use its original provider glyph projection. The Android reader keeps its original sidebar packet fields.

Scene `12` contains an actual demo fork, `devbox/t-fork-1`, next to the ordinary source row. The shared `forked_from` predicate supplies the fork state, with the distinct branch icon in the metadata line. This fixture could not identify the extra mark in the owner's earlier crop with certainty. The documented WPF title-line PR badge and its merge state remain as described in D119. The owner's crop contained live thread names and is absent from these artifacts.

Scene `36` includes the direct-worker count, real harness captions, distinct git branch and count marks, and a normal branch-bearing thread. The symbols come from the shared icon table. `discovery@older` shows the section's “Show older” and “Load more older sessions” controls. The shared caption, text inset, button hit height, hover, pressed, and focus tokens supply the control paint. `discovery@sessions` shows the separately revealed section. The egui `35` strip checks the floating rail preview, which uses the same sidebar metadata as a full row.


## Results

The final run returned 14 WPF captures and 16 same-host egui before/after pairs at 1280 × 800. All 16 egui anchor sets are exact. The intended caption changes stay inside sidebar metadata and the floating preview in scene `35`. That preview accounts for the 519 changed pixels per theme outside the sidebar itself. The WPF and egui fixture comparisons use the same themes and named scene poses.

The Portal API header keeps the same 50 × 24-DIP eye face across all three poses in both themes. Its hit remains 50 × 32 DIP. The 24 × 24-DIP dots are hidden at rest and visible in hover and keyboard focus. Compared with egui, the WPF eye is 3.59 DIP to the right and the dots are 4 DIP to the left. Both use the same hit sizes. The Portal API “Show older” button has a 77 × 32-DIP hit at (36, 392) in both renderers, with the caption at x44. The sidebar uses the shared people glyph for the direct-worker count and the shared fork glyph only beside the actual fork. The 280-DIP WPF row can retain git counts while truncating its branch. The existing egui fit gives up the git counts first in that example.

The six group captures are in job `f79f351bc3ff4cfe8e0e62ad9df3b80c`. The eight row captures are in job `1d0945660a9b4d7081ed21e2824307b38`. Native job `9d63e530ba6d471382181e2824307b38` passed 42 key steps across two themes, with a single verified foreground HWND per theme. Direct eye activation and the context menu's discovery item both expose the Discovered caption. The eye name then says “Hide discovered sessions”. Reversing either path removes the caption and restores “Show 10 discovered sessions”. Pressing the title controls reports “Collapse Portal API”, “Expand Portal API · 4”, and “Collapse Portal API” in order.

Offscreen poses provide the hover and focus paint. Native input coverage is keyboard-only and uses the dedicated demo.

The targeted Rust checks passed all four core row-projection tests and all eight WPF sidebar tests. Those include a positive older-session request from the group menu and the real-fork predicate with unchanged metadata.
