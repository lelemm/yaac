# WPF composer action layout (B07)

Source commit `76c5925ac0ad1e64a75ae36cc8cbd06000f501a2` changes the WPF composer. The native button order starts at the right with Stop, Send now, and the primary action. The available controls wrap to the right edge of the next row. The attachment button uses the shared diagonal paperclip resource. The existing button handlers and keyboard navigation remain in place.

The official self-locking package helper published the candidate with its controller compatibility guard. The exact-base and candidate packages carry the same Windows controller from `78903c21d024f65c0e198d5b73f0805f668aab88`. The Arch load check read 7.68 before and 7.46 under the lock. Both checks reported 12 GiB available and steady swap. [Build log](build.log) · [Runtime paths and hashes](runtime.tsv).

The same Arch host rerendered the three named Windows demo scenes using the pinned egui binary from approved main `210f355bb3342cb57857b21726229d8212385724`. For both themes, the six original PNGs and six anchor sidecars match byte-for-byte across the fresh render, the archived approved render, and the Round 3 candidate. [egui hashes](egui.tsv).

## Windows measurements

The comparison uses the wide Usage scene, 720×600 chat, and the 960×600 browser split in both themes. The table lists viewport-space `[x, y, width, height]` rectangles in DIPs with signed candidate deltas against egui. Empty hit coordinates indicate that the renderer did not expose an actionable hit rectangle for that control. [Action and composer rectangles](geometry.tsv).

All six exact-base fixtures and all six candidate fixtures passed in the Windows console session. The absolute picker positions, identical across themes, were:

| Scene | Approved egui | Exact-base WPF | Candidate WPF |
| --- | --- | --- | --- |
| Wide Usage | (896, 710) | (905, 710) | (897, 710) |
| 720 chat | (336, 474) | (345, 482) | (337, 482) |
| 960 browser split | (388, 474) | (178, 446) | (388, 478) |

The picker hit target measured 32×32 in every capture. In the split, Stop, Send now, and Queue are now on the first row, with the picker at the right end of the second row. Queue measures 88 DIP wide across the candidate cases, up from 80 in the exact base and equal to the reference button. The compact editor and action rows retain their exact-base vertical placement, with +8 DIP in 720 chat and +4 DIP in the 960 split versus the egui reference. The older Round 3 split capture put the base picker at y450.

The crops show the candidate diagonal glyph in both themes. Residuals include native font rendering, Stop's one-DIP width difference, and the missing running-turn hint in WPF. The existing controls row and footer are outside this change. The prior timeline capture for `100@e-pane` showed a single-row action cluster and a separate four-DIP controls-row height difference.

- Wide Usage composer crops. [Dark](dark--36@usage.png) · [Light](light--36@usage.png)
- Narrow chat composer crops. [Dark](dark--narrow-720x600-chat.png) · [Light](light--narrow-720x600-chat.png)
- Split browser composer crops. [Dark](dark--narrow-960x600-browser.png) · [Light](light--narrow-960x600-browser.png)
- Raw anchors and job receipts. [Exact-base WPF](base-captures/) · [Candidate WPF](candidate-captures/)

## Native keyboard checks

The capture queue runs the isolated synthetic 720×600 chat in both themes. The plan focuses the picker through UI Automation, then uses Shift+Tab and Tab to leave and return to it while the existing actions are visible. The plan sends no action activation keys and opens no file picker. [Native probe plan](composer-keys.json).

Both exact-base and both candidate probes passed in the Windows console at a verified 720×600 client size and 96 DPI. All four traces recorded the same sequence of focus targets, Attach files…, Dictate, Attach files…, Dictate, Attach files…. Stop, Send now, and Queue stayed present during the checks. The control script rechecked the foreground renderer and client dimensions before each key. [Exact-base native receipts and traces](base-native/) · [Candidate native receipts and traces](candidate-native/).
