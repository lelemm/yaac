# Commander keyboard ring retake

The candidate is `71de1f6b3fd7ad3eaad4ea25da09e672e2090a74`.
Arch built the WPF package from detached
`9138229169d8f7ea204297a24bd7f2a7d8a35de0`, a cherry-pick of the
candidate paint commit onto
`843972d0b8f80246be418eb947d252cab336f333`. The detached build's
`tools/wpf-preview`, `crates` and `Cargo.lock` match the candidate
exactly. This build excludes the intervening daemon merge so that the standard
capture helper can reuse the pinned controller under its normal source guard.
The package was published .NET-only with
`build-package.sh --reuse=843972d0b8f80246be418eb947d252cab336f333`.
The controller and scene catalogue match the baseline package hashes.
[Package SHA-256 manifest](package.sha256).

VM capture job `5523fa4dc5e84696ad3b55e681fbc17a` passed all four named
fixtures in the order shown below. The PNGs and anchors are raw VM outputs.
The comparison baseline is `18968c488c594f89c4e73771923e142dbb640bcf`
at `.exp/result/commander/batch-1`. [Raw receipt](capture/receipt.json).

| Theme | Scene | Dimensions | Anchors vs baseline | RGB changes vs baseline | Changed pixels in top two Fork rows |
| --- | --- | --- | --- | --- | --- |
| Dark | `64@keyboard` | 1280 × 800 | Byte-identical | 2,516 | 1,150 |
| Light | `64@keyboard` | 1280 × 800 | Byte-identical | 2,516 | 1,150 |
| Dark | `64@hover` | 1280 × 800 | Byte-identical | 0 | 0 |
| Light | `64@hover` | 1280 × 800 | Byte-identical | 0 | 0 |

The hover PNGs are byte-identical to baseline. All keyboard RGB changes
are within the Fork row at `x=344, y=228, w=580, h=48`, and the Fork
label, shortcut and hit anchors are exact. The dominant added ink
is `#C9CED6` in dark and `#3A4050` in light. Alpha is unchanged for all
four frames, with 2,965 pixels at 254 and 1,021,035 at 255 in each frame.
An Arch same-host retake of pinned egui `f60551cdf60e7111ddbdc6fe366177e2e9729f56`
uses the same RGB-change test for both renderers. In the top two rows both
renderers change 1,150 pixels in each theme. Of those, 1,142 egui pixels and
1,138 WPF pixels match the exact shared focus color. The full change masks
differ at 8 pixels in dark and 6 in light. Of the shared changed pixels,
83 dark and 85 light differ in RGB. These are measured renderer paint
differences within the Fork ring.
[Pixel counts and PNG SHA-256](comparison.json).

## Native navigation

Guarded native job `1e584a44f0214fd98d71314b60ec6e72` passed all five
assertions per theme on `66`. Shift+Tab entered Back, Tab returned to the
query, Down kept focus in the query, and the first Escape returned to the
root query with Fork visible. The second Escape closed Commander and WPF
reported focus on the demo window. The foreground HWND stayed constant in
each trace. This pre-opened fixture has no recorded keyboard opener, so the
result only establishes focus restoration back to the root query.
The first archive read hit a host reader indentation bug. The channel owner
fixed it and the raw receipt and traces were fetched from the original job.
[Plan](native-plan.json) · [Receipt](native-ring/receipt.json).

## Disabled provider caption retake

The second source stage is `31d2203c3137d1706560880957c30f97fe16af73`.
The capture package reproduces its WPF sources via detached
`5ff3ae69c1b56540005e342bcdd1a6f782f00d40`, which applies both C#
commits to the same pinned controller source. The official .NET-only
publisher used the same controller reuse argument. The WPF tree
`f6acb6004f75bc4e136eb911c128ec035ccbe6c7`, crates tree
`fd3146297e0028496d71c29a5deb7b4bbb627fe9`, and Cargo.lock blob
`39249ec6909c2a6f52d68827196a40d5e8fcd24c` match the second source
stage exactly. [Package SHA-256 manifest](disabled-package.sha256).

VM job `c65f337a2eda4ee0b598298b1868dc51` returned six valid 1280 × 800
PNG and anchor pairs, with byte-identical anchors and zero alpha changes in
all six comparisons.

| Scene | Dark RGB changes | Light RGB changes | Changed region |
| --- | ---: | ---: | --- |
| `66@disabled` | 501 | 472 | Provider detail only, x=381–502, y=184–196 |
| `64@keyboard` | 773 | 727 | Disabled Next unseen finished thread detail and Ctrl+U shortcut, x=381–910, y=646–674 |
| `64@hover` | 773 | 727 | Same disabled detail and shortcut pixels as keyboard |

The disabled provider title is pixel-identical. Six solid detail pixels
in each theme switch from muted ink `#9AA2AF` / `#5B6472` to unavailable
ink `#8891A0` / `#646E7C`. The Fork row pixels are exact for both keyboard
and hover compared with the first paint stage. All changes preserve copy.
[Raw receipt](disabled-capture/receipt.json) ·
[RGB and SHA-256 comparison](disabled-comparison.json) ·
[Same-host pinned ring comparison](pinned-ring-mask.json).

In the same caption crop (x=380–509, y=181–198), pinned egui and
corrected WPF each contain the expected unavailable ink with no exact
muted-ink pixels. The exact ink count is 7 dark / 1 light in egui and
6 in each WPF theme. Glyph rasterization still differs across renderers.

Guarded native job `72829e1bd97c46ee91f5e46e09e46a21` passed both
`66@disabled` runs. Down and Enter kept focus in the query and the model
step remained open. Escape returned to the root with Fork visible and a
second Escape closed the overlay. The renderer HWND remained foreground
through every step. The plan watches the real query, Back and Fork UIA IDs.
It verifies the only model option cannot be activated via Enter in this
fixture. Its slash-containing UIA ID falls outside the probe's ID grammar
and was not sent to the worker.
[Plan](disabled-native-plan.json) · [Receipt](disabled-native/receipt.json).
