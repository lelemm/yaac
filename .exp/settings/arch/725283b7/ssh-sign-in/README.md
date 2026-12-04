# SSH sign-in sizing

Both WPF renderings use the shared field and footer descriptors. Field widths, heights, and Browse/Show anchors now agree horizontally at the diagnostic tolerance. Password and key-file scenes still have 89 and 87 diagnostic deltas per theme because their form groups and scroll positions differ vertically. Whole-frame raster improves from 13.20% to approximately 8.6% for password and from 13.68–13.69% to approximately 10.7% for key file. The shipping password fixture contains a fictional masked value. The WPF capture starts with an empty native credential box.

Guarded native jobs `7ddfb45d49c540a1a7cbb2433cde58fe` and `98f723a09faf4a20892b1d203b564c11` pass both themes. Password and key file focus travel in both directions between the native fields and the adjacent Show/Browse controls. Escape closes sign-in and leaves Settings open. The tests do not connect, reveal credentials or open a file chooser.

All 14 egui fixture/theme pairs are unchanged. The sibling reports compare the actual anchor and paint data to the pinned shipping reference.
