# P591 windowed timeline in WPF

Source `adcac950bf3479cb2847d9a5d70e45271fd0b5fe` based on `b73f85de8816d07bb5d455901acb9f260e00285f`. The Rust bridge projects the shared marker series, window, cell geometry, page labels, and scrollbar thumb/track. The native renderer reports the realized reading range and sends page, wheel, drag, reveal and follow requests. Browsing the rail leaves the transcript pin alone. Transcript navigation resumes following.

## Paint and controls

The exact approved egui reference is `fb94f1f41ce74a27bf2da9b2f8ffe029f92b37de`. Both egui binaries rendered Windows demo fixtures on Arch with isolated profiles, Lavapipe and zoom 1. The WPF standard captures used code `0fe553f9f39476fe0c3a4eef5b0825a033e715de`. Subsequent changes let the focused page button receive Enter and reset manual browsing when selection clears.

The fixture-only source `ca8943d00eb63b5b19e872624f08ef83d7117448` starts from the same implementation and supplies named previous-page and compact screenshot states. The two egui binaries have identical rail pixels and timeline anchor JSON on the 14 ordinary theme/scene pairs. Some pixels outside the rail differ between the approved and combined trees. The supplemental fixture comparison is between that explicit proof source's two renderers.

- Wide newest and middle long views show 35 marks at a 12-DIP pitch in both themes and renderers. The newest view shows only the earlier-page button. The middle view shows both page buttons. The middle WPF first cell is `pl67-u` while the reference starts at `pl61-u` on its reading position.
- Wide and 720 short conversations show six centered marks, including the original demo prompt, with no paging buttons or scrollbar.
- Previous-page pictures show the same first and last visible cell IDs in both renderers. The wide page has 35 marks. The 720×600 page has 18. Both have earlier and later buttons and the narrow thumb. These are offscreen captures of the explicit compact client size.
- The 960 browser split fits 16 marks in WPF and 15 in egui. Both show both page buttons and retain 12-DIP pitch. The compaction control shows two boundaries in both themes. Scene `100` retains the historical `pl17-u` pin and “Jump to bottom” copy.

[Standard capture receipt](wpf-standard/receipt.json), [standard measurements](rail.tsv), [fixture capture receipt](wpf-fixture/receipt.json), [fixture measurements](manual-rail.tsv), and [exact executable hashes](runtime-manifest.tsv).

The Arch bridge regression verified manual paging, stable manual position after a viewport remeasurement, resumed follow, and selecting a conversation again after clearing selection. The egui pointer regression verified paging, wheel isolation, thumb drag and transcript navigation. [Test results](tests/results.txt) and [selection reset rerun](tests/selection-reset.txt).

## Native keyboard

On the final code, Start at the live end shows “162 earlier prompts.” Enter on the earlier button keeps that button focused and exposes “131 earlier prompts” and “31 later prompts.” Activating Later removes that button and transfers focus to the rail. Throughout paging, `pl191-u` stays realized and the transcript's jump control stays absent. Home and End reveal marker windows before Enter navigates the transcript to the first and last prompt. The short rail's group chooser also opens, selects a prompt and returns focus to the rail in both themes.

[Paging and direct navigation](selection-pages/receipt.json) and [short-rail group focus](selection-short-group/receipt.json).

The Windows runner verified foreground input for keyboard paths. Wheel and scrollbar pointer input are covered by the existing shared egui input regression and WPF descriptor/source checks. Compact manual paging is pictured offscreen.

Home then Down selects the shared “Context compacted” mark. Enter keeps focus on the timeline with the exact compaction row present. The row was already in the realized view in this fixture. Both themes passed. [Compaction probe](selection-compaction/receipt.json).

The final source's repeat captures of the wide long rail and the historical `100` pose match the earlier reviewed WPF frames in decoded pixels and anchor JSON in both themes. [Final-source capture receipt](selection-captures/receipt.json).
