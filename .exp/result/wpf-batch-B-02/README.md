# B08 Composer Agents selector height

The WPF Agents selector uses the shared 32 DIP control height already used by the composer model selector. Its measured height moves from 28 to 32 DIP in all six captures. The native control opens the Agents policy menu.

- Baseline source `2d96f0b17a28d623e1b28f9a0eadcdbf746cc4ce` and evidence `f11ac8bf153b58e7774149c7d31b9abe11360569`.
- Terra source `edc94427165c9be27c23388121677e2a4dd84caf`. Integration source `c2a43e58dddb98845cf4c9ab1cdbf95273056764`.
- Pinned egui source `210f355bb3342cb57857b21726229d8212385724`. Binary SHA-256 `6a8ecc041736e00f30b79297d75ce70e38f76a6281069ce28d6ac5214fbd9df6`.
- Arch .NET publish reused the exact baseline controller. [Windows package hashes](windows-package.sha256).

| Fixture | Before x/y/w/h | After x/y/w/h | Pinned x/y/w/h |
| --- | --- | --- | --- |
| Usage | 805, 760, 80, 28 | 805, 758, 80, 32 | 822.03, 758, 82.88, 32 |
| 720×600 chat | 413, 532, 80, 28 | 413, 530, 80, 32 | 430.03, 522, 82.88, 32 |
| 960×600 browser | 112, 562, 80, 28 | 112, 558, 80, 32 | 112, 558, 82.88, 32 |

The coordinates apply in both themes and to the visual and hit rectangles. Usage and narrow chat changed only the Agents selector anchor. At 960×600, its wrapped second row gets 4 DIP taller and moves the composer and adjacent transcript contents up by 4 DIP. The 28 changed anchor IDs per theme include the attachment picker and context label, whose vertical errors increase. Across all six frames, 248 shared rectangles still exceed 2 DIP in at least one coordinate. The number of coordinates exceeding 2 DIP falls from 524 to 508, and no additional rectangle crosses the threshold.

The width, 720 and Usage x positions, 720 y position, and two-tone label paint remain residual differences. WPF does not report a text rectangle for this selector. In dark Usage, the capture also has a text-only pixel difference elsewhere in the transcript; that region's anchors are identical. The narrow chat and light Usage frames have identical decoded RGB before and after.

Original files are in `before/`, `after/`, and `pinned/`. At-scale crops and before/after anchor JSON are in `comparisons/`. [Capture receipt](after/receipt.json).

The [native receipt](keyboard-720/receipt.json) verifies 720×600 DIP and the foreground guard in both themes. Enter and Space each open the policy menu, Down reaches **Ask for permission**, and Escape returns focus to the Agents selector. No setting is selected. The 960×600 measurement comes from the guarded offscreen capture; the native resize preset is restricted to supported 720×600 scenes.
