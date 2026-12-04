# Related agents evidence

Code checkpoint `9a508891d824e97e08298ed010539133c710ab9c`, after `ba59db7fad454da6cf174151f9389875db6ae5e1`. Evidence import `374e4f0c8f4d9ee687b987e04d2e92603c97dfb3` is the comparison base, outside the component changes.

The same-machine baseline is the shipping egui executable from `f60551cdf60e7111ddbdc6fe366177e2e9729f56`, SHA-256 `a4627ab75454d49991568005bf164b4b36a72e75f9154571ef012db284c97d10`. Two independent runs of all 10 scenes in dark and light at zoom 1 produced identical dimensions, full-frame pixels, and anchor JSON across all 20 pairs. Each scene ran in its own process with an isolated profile. The six original archived anchors also match the same-machine baseline. Archived PNGs differ by 8–549 pixels depending on the frame.

Geometry uses an absolute tolerance of 2 DIP for each of x, y, width and height. Pixels are compared before any resampling, and visual crops use the outward-rounded reference anchor. A missing anchor or dimension mismatch is recorded separately from a measured delta.

The archived WPF 360 thread title was 49.03 DIP too wide. The 720 pill began 25 DIP too high and was 51 DIP too tall.

## Build sources

- Component tip `f529e94ff0d2ae3df3f0eb8b9589ed00838696ec`, WPF DLL SHA-256 `8c87699f6d7cb9f95a6a637fd3bc3c19a89ccf9277f1817941b1554c106a3d45`.
- Checkpoint `7a8fcbc681e0abb3712fc44ba634211922710bdc` produced the main visual and native batches. Its WPF DLL SHA-256 is `108b6241f30f6aa50be115c96f8f1e519b98a85e018af1b37649dfac2ee7e200`. The tip follows with a C#-only correction to the terminal split span and expanded card centering.
- Reused controller checkpoint `9a508891d824e97e08298ed010539133c710ab9c`, Windows executable SHA-256 `ede02f98c0f123376de803b15427d215c6a0448b2d6b143d7229c1543bc754a3`.
- Linux egui candidate SHA-256 `fbeca3fd6a3ad5c9aacdefe1df3929bce1758abe63196bad48d6bcbf46cdd9a3`. All 24 shipping/candidate comparisons match at frame dimensions, full-frame pixels, cropped pixels, and complete anchor JSON. The subsequent changes affect C# and XAML exclusively.

## Split width coordinate conversion

`yaac-core::shell_layout::chat_split` provides the logical conversation share used by egui and emitted by the controller as `splitChatWidth`. At 960 DIP, the share is 448 DIP. WPF draws 443 DIP of chat followed by a separately arranged 5 DIP divider. The agents hook adds that measured divider width back to the physical chat width before comparing with the shared `agentsPill.floatingMin` (448 DIP, exported from `AGENTS_FLOATING_MIN`). It subtracts the same measured width from the shared pill margin to align the right edge in the WPF coordinate space. The pill's vertical start follows the actual pane top. The threshold, compact reservation, overflow cutoffs, and variant dimensions remain shared descriptors.

## Earlier runtime checkpoints

The first checkpoint used `9a508891` for both the renderer and controller. Job `d1f90c1d6aa54755b71bd25924638445` returned four narrow captures. In both themes, the 360 title width residual dropped to +1.03 DIP and the compact visual and hit rectangles matched exactly. The three 720 pill row visual and hit rectangles and the pill bounds matched exactly. WPF and egui rasterized the badges and text differently. Job `69b0b6e8eeca484189e4e6b3fbda8cec` returned 02 and 960 captures in both themes and exposed the 443/448 DIP split conversion problem, the uncovered dock caption, and title truncation beside the PR controls. Job `6178db63196144378161d81e05d8070a` returned both many-agent states in both themes.

Native job `e4a7986044834fe995a396441ec06e4e` passed both themes at checkpoint `9a508891`. Shift+F10 on `agents.dock.row.gpu-box:t-index` opened the in-window agent menu and focused `menu.item.copyId`. Escape restored the same row. Tab focused the primary PR button and Shift+Tab restored the agent row. The receipts record dedicated foreground HWND/PID checks.

## Final component measurements

Job `d9380172768a4a26a4b528da724518cc` captured final 02 and 960 scenes in both themes. The 960 pill is [440, 231, 44, 194] DIP in both renderers, and every pill row's visual and hit rectangle also matches exactly. The corresponding pill crop has 2,163 changed pixels out of 8,536 in dark and 2,242 in light. On 02 the full dock rectangle [980, 0, 300, 800] DIP now matches exactly. The index-rebuild title width residual fell from −32.91 DIP to less than 0.01 DIP. Its visual row remains +3 DIP lower and its text +4.6 DIP lower. The dock crop has 29,350 changed pixels out of 240,000 in dark and 29,338 in light. The remaining visible differences include row metadata ordering, status colors, PR badge treatment, and rasterization. The 02 composer Agents hit rectangle is 17.03 DIP left and 4 DIP shorter than the reference. At 960 its x coordinate agrees and its y coordinate remains 4 DIP lower.

## Native coverage limits

The authorized worker can exercise named UI Automation controls and the documented 720×600 client preset. The 360 and 240 fixtures are synthetic offscreen frames. Physical keyboard operation at either synthetic width requires a separately authorized client-size path. The compact caption probe uses the same control in a fullscreen-browser scene at an interactive window size.

The allowlist covers navigation, activation, Escape and Shift+F10. A dedicated demo job with a real working folder and explicit text-key authorization is required to verify the file mention path. Focus the composer Editor, type `@`, narrow to a fixture file, move with Up/Down, select with Enter and repeat with Tab, then reopen and use Escape. Check the inserted path and preserved surrounding draft, and leave the draft unsent. The related-agent shortcut requires an authorized Alt+Down step that opens the shared Related command picker and verifies the target agent before Escape or open.

Job `59bcb9bb1d2f482aa409e3a47b3432c7` captured final 360 caption and 240 strip fallback scenes in both themes. The 360 title width remains +1.03 DIP. The caption and strip trigger visual and hit rectangles are exact at [184, 4, 32, 32] and [8, 200, 32, 32] respectively. The count text on both trigger placements differs by [0.39, −1.20, −0.01, +0.40] DIP. The control crops have 220 changed pixels out of 1,024 in dark and 224 in light for both placements.


## Final native results

Job `186e0cad7cf4419ea937ba31adb5ff84` passed dock and undock in both themes on checkpoint `7a8fcbc6`. Enter on Undock focused `agents.pill.row.gpu-box:t-index`. Down opened the card and focused Dock. Escape returned focus to the same pill row. Down followed by Enter docked the panel and restored focus to Undock.

Job `775fced68a3a4ad6b6385ea77c1c6b42` passed overflow activation and Escape in both themes. Enter on `agents.more` focused `agents.card.row.local:t-many-cl03` (Wait for the review), the first hidden agent. Escape closed the card and returned focus to More. Its accessible label was `more (23 · 1 alive)` in both traces.

Job `123021ccd4fc421fa92554d7cb514373` passed the 720×600 interactive probe in both themes. The guest verified the physical client area at 720×600 DIP and 96 DPI before every key. Down opened the card and focused Dock, Escape restored the index-rebuild pill row, Tab focused search-service, and Shift+Tab restored index-rebuild.

Job `51b2ff703e8b4fcc9e006ad7bc041b26` returned the final 720 and F4 live pill frames in both themes. The 720 pill [664, 251, 44, 194] DIP and F4 pill [1224, 360, 44, 220] DIP match the reference exactly. The respective dark and light crop pixel residuals are 2,164 and 2,239 out of 8,536 at 720, and 3,460 and 3,562 out of 9,680 for F4. The live state glyphs are present. Their ring, spinner phase, glyph and text rasterization differ by renderer.

Native job `1e2797da8c4e4d50868c6f0c0896016e` verified the compact caption control in the fullscreen-browser scene in both themes. Down, Enter and Space each opened the same card and focused Dock. Tab reached the budget time control, Shift+Tab returned to Dock, and Escape restored focus to the compact caption trigger.


Job `c0530915b61c42e497933d9050f132bf` captured full-chat split and maximized terminal checkpoints at 960×587 in both themes. At checkpoint `7a8fcbc6` the full-chat split placed the pill 3 DIP above the reference and preserved the 44×149 DIP size. The maximized pill was exact at [904, 191, 44, 245] DIP. The follow-up derives the logical split span by adding WPF’s measured grip row to the conversation area, then centers the pill in that span.

In all six 360, 720 and 960 dark/light frames, Close, Maximize, Minimize and Add pane retain their visual anchors. None of their rectangles intersects the applicable agents trigger.

Native job `9c3045057da945e8aef43a0127aad28a` passed the composer Agents selector in both themes. Enter opened the selector, Down focused Ask for permission, and Escape restored focus to `composer.controls.agents`, whose accessible name was `agents: ask`.

Job `d5254a0ef2244175ba110b32b86d6f93` verified the checkpoint 130 and 133 overflow frames in both themes. Their pill bounds are exact at [1224, 253, 44, 334] and [1224, 266, 44, 309] DIP. The visible copy matches `more`, `(23)`, and `1 alive` or `3 alive`. The crop residuals are 4,608 and 4,737 pixels out of 14,696 for 130, and 4,937 and 5,048 out of 13,596 for 133, in dark and light respectively.

Job `985f80e54ded4949b212e92c26efdd8b` reran the card and all three terminal placements after the tip's coordinate corrections. In both themes the card's [968, 52, 300, 736] DIP visual rectangle, full-chat pill [904, 185, 44, 149] DIP and maximized pill [904, 191, 44, 245] DIP are exact. The ordinary open terminal pill is 1 DIP higher with matching x and dimensions. The Dock button inside the card remains 6 DIP lower and 10 DIP shorter than egui. The card crop has 64,374 changed pixels out of 220,800 in dark and 66,221 in light. The full-chat pill crop has 1,749 changed pixels out of 6,556 in dark and 1,812 in light. Full-frame and all collected anchor residuals are in the TSVs.

The effective final set contains 24 WPF frames from 12 fixtures and 12 native traces from six paired jobs. The card and terminal scenes use tip `f529e94f`, which changes only their coordinates. The other final frames and native probes use `7a8fcbc6`, except the dock row menu probe at `9a508891`. The named checkpoint directories preserve the earlier comparison frames.
