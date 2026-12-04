# Final Commander verification

Windows controller and WPF renderer were built from exact
`6c511390768e394db9a8790af88c40421faaa41d` using the official
`build-package.sh --rust` under the shared build lock. Linux egui was
rebuilt from the same source under that lock. The commit adds an opt-in
demo fixture for a real Commander opener and the editor's stable UIA ID.
The package catalogue for the VM job was generated from `SCREENS` and
`OPT_IN_SCREENS` in that source. [Package SHA-256](package.sha256) ·
[Scene catalogue](scene-catalog.json).

The initial WPF frame reference is `18968c488c594f89c4e73771923e142dbb640bcf`.
For corrected appearances, the frame reference is the second paint
stage in `a3acb790d8cde3af500617c554796d485dd903b8`.
The latter archive also contains analyses and native traces for the ring
and unavailable caption changes.

The matrix runs 64, 64@hover, 64@keyboard, 64@min, 64@scrolled, 65,
65@empty, 66, 66@back-hover and 66@disabled in dark and light via the
serialized Arch VM queue. Frames and anchors are included as returned.

## Native keyboard

Job `75716f3e34d44ff8805d2670d48975c3` passed in dark and light.
Focus began on `composer.editor`. Ctrl+Space moved focus to
`commander.query`, Down kept the query focused with Fork present, and
Escape removed Commander and restored focus to `composer.editor`.
The foreground HWND remained fixed for all steps, dark `0x12a0224`
(PID 3688) and light `0x123029e` (PID 7932).
[Plan](opener-plan.json) · [Raw receipt](opener/receipt.json).

## Same-host egui

All six frames (64@hover, 64@keyboard and 66@disabled in both themes)
matched the pinned shipping egui `f60551cdf60e7111ddbdc6fe366177e2e9729f56`.
PNG bytes, 1280 × 800 dimensions, decoded RGBA, viewport, anchors and
regions are all exact. Both binaries used the same ordered offscreen
invocations with isolated profiles, zoom 1 and Lavapipe. The pinned
binary SHA-256 is `a4627ab75454d49991568005bf164b4b36a72e75f9154571ef012db284c97d10`.
The candidate binary SHA-256 is
`336e22a33a7b279496238561c124fb8237ca2062dddce1cba6f37185ecaeb8c2`.
[Scene input](egui-scenes.txt) · [Per-frame equality](egui-comparison.json).

## WPF matrix results

All 20 frames are 1280 × 800 and anchor JSON is byte-identical to the
original WPF matrix (0 DIP residual for every visual, hit and text
rectangle). The comparison uses the second paint-stage PNG for
64@hover, 64@keyboard and 66@disabled, and the original matrix PNG for
the other seven scenes. Twelve frames are byte-identical to their
reference including the six paint-stage repeat captures. All 20 alpha
planes are exact. The other eight frames change only unavailable
details and shortcut captions. Commander row title pixels, the Back
button, the query, the scrollbar and pixels outside Commander rows
match the references. Copy stays the same.

| Scene with caption changes | Dark changed RGB pixels | Light changed RGB pixels |
| --- | ---: | ---: |
| 64 | 773 | 727 |
| 64@scrolled | 5,889 | 5,569 |
| 66 | 501 | 472 |
| 66@back-hover | 501 | 472 |

The Fork ring mask still differs from pinned egui at 8 pixels in dark
and 6 in light, with 83 and 85 differing RGB pixels respectively on the
shared mask. Both renderers use the exact same dominant focus color.
Caption ink matches the pinned palette, with the glyph rasterization
differences documented in the paint-stage archive. These are scoped
paint and geometry checks. [WPF frame comparison](wpf-comparison.json) ·
[Exact final ring comparison](ring-mask.json).

| VM capture job | Fixtures |
| --- | ---: |
| [8d22fec7e1d54a10b7e05f5b94d2a34c](wpf/batch-1/receipt.json) | 6 |
| [707697029f96407f8b0045e6eaef7d39](wpf/batch-2/receipt.json) | 6 |
| [7b7450d934f5483c9f1b645714792098](wpf/batch-3/receipt.json) | 4 |
| [a9426e24257d4805bd607d22489a2653](wpf/batch-4/receipt.json) | 4 |
