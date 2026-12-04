# WPF timeline viewport

Source `f4b3e49ff4ba2188331783234de23f47f44758c0`, based on `78903c21d024f65c0e198d5b73f0805f668aab88`. Both Windows packages ran in the isolated Arch Windows fixture queue. The candidate package rebuilt the Rust controller and published the WPF renderer. The receipts record each dark and light job.

The rail uses the full chat viewport's horizontal bounds and the native scroll presenter's vertical bounds. The centered reading column, row virtualization and scroll controls retain their native geometry. The shared `go_to` request uses the same scroll pin as a native timeline jump, with no focus transfer.

The Arch egui candidate and approved executable used synthetic Windows fixtures, isolated XDG roots, Lavapipe and zoom 1. All 26 candidate frames match the approved reference in PNG bytes, decoded pixels and anchor JSON, including the two sender controls. The existing round-three egui executable also reproduces the 24 original timeline and layout theme/scene pairs in this batch.

- [Scene list](scenes.tsv), [egui comparison](egui-unchanged.tsv) and [runtime manifest](runtime-manifest.tsv).
- [Windows package hashes](windows-package.sha256) and [base capture receipt](wpf-base/receipt.json).

## Measured geometry

Both themes have the same measurements below. Rectangles are `[x, y, width, height]` in DIP. The WPF reading region and composer editor match their exact-base positions and dimensions in all 24 pairs. The five long-conversation captures place `pl17-u` 16 DIP below the top of the viewport, at y=88 like the reference. The exact-base full-width poses instead showed the newest turns, with `pl31-u` visible and `pl17-u` outside the viewport.

| Scene | WPF base rail | WPF candidate rail | Approved egui rail | Candidate / egui cells |
|---|---|---|---|---|
| `100`, `100@group` | [348, 100, 32, 488] | [280, 100, 32, 488] | [280, 100, 32, 488] | 9 / 9 |
| `100@e-min` | [72, 100, 32, 288] | [48, 100, 32, 288] | [48, 100, 32, 288] | 9 / 9 |
| `100@e-pane`, `100@group@e-pane` | [48, 100, 32, 256] | [48, 100, 32, 256] | [48, 100, 32, 252] | 8 / 7 |
| `feedback-960-compaction` | [80, 121, 32, 267] | [48, 121, 32, 267] | [48, 116, 32, 272] | 1 / 1 |
| `feedback-1280-compaction` | [280, 121, 32, 567] | [280, 121, 32, 567] | [280, 116, 32, 572] | 1 / 1 |

The full-width tooltip and group menu match the corresponding approved rectangles, [320, 258, 280, 60] and [312, 268, 280, 160]. The split tooltip y144 is 1.45 DIP below the reference. The split group menu is at y168 versus y150 and contains prompts 7–10 versus 5–8 because the 4-DIP composer wrap height difference changes the shared cell grouping. Both compaction scenes retain two 5×3 marks. Their y coordinates round 2.5 DIP lower because the WPF heading takes 5 DIP more at the top. The 1280-wide compaction frames are pixel-identical to exact-base WPF.

The WPF prompt row in the full-width scene is 59 DIP high versus 38 in egui. The WPF jump pill appears in the full-width and split scenes once the view goes to the middle. The egui reference has no jump pill anchor in those poses. In `100@e-min` both record it, at [418, 388, 173, 24] WPF versus [420.33, 388, 167.34, 24] egui.

The 720 client, narrow browser split, wide browser split and F11 Chat and Browser poses use the existing shipped fixtures. They contain no active rail in either renderer. The base and candidate WPF frames match pixel for pixel in both themes for all five controls.

[Candidate capture receipt](wpf-candidate/receipt.json).

## Native keyboard proof

Dark and light `100` passed in [job ee91e08cb6b44d74867e2a158d0f7f46](native-timeline/receipt.json). Home kept focus on the rail. Space opened a group and focused its first row. Down selected the next prompt, `pl0-u`. Enter realized that transcript row, showed the jump control and restored focus to the rail. End then Enter realized `pl31-u` while keeping focus on the rail. The worker verified the foreground HWND and renderer PID before each key.

The prior [native 720×600 control](native-720-control/receipt.json) used the dedicated desktop and the existing sidebar focus/menu plan.

The exact candidate also passed the pre-existing sidebar key plan in both themes. The worker measured a 720×600 DIP client area before each key. [Candidate 720×600 receipt](native-720/receipt.json).

## Sender control

The two `03@from` candidate captures have identical PNG pixels and complete anchor JSON to the independently captured exact-base sender proof. Their reading viewport is [312, 93, 668, 523] in both WPF versions. The sender link is [344, 93, 239, 20]. The approved egui transcript starts at y88 and places the sender link at y91.

[Base sender receipt](wpf-sender-base/receipt.json), [candidate sender receipt](wpf-sender-candidate/receipt.json) and [full geometry table](geometry.tsv).
