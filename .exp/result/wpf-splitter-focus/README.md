# Sidebar and dock splitter paint verification

Candidate source `e32c38fc91e761226df80807539858a9ba6ad6f0` was built with its own Rust controller and self-contained WPF renderer. The original base is `09a57256c6a50d3789a8ccfd9e7aa85c2a25c722`. Its local comparison source `31cdba77dc13ed43586f476624d9625ffdd49912` adds the corresponding opt-in hover fixtures and preserves legacy color, width, and egui runtime hover predicate. The fixture-only patch is retained here as `base-fixture-only.patch.gz` for reproduction.

The controlled scenes are `feedback-1920-dock`, `feedback-1920-dock@sidebar-hover`, and `feedback-1920-dock@agents-hover` in dark and light. The VM captures use the existing dedicated demo and serial queue. Linux egui runs offscreen on the same Arch host, with isolated profiles and the same `--demo fleet --host windows --zoom 1 --offscreen` invocation for both builds.

`paint.tsv` identifies solid paint columns using the dominant exact RGBA value over at least 90% of the middle body sample. The divider anchors locate the sample and actual pixels establish the ink and width. `pixels.tsv` compares whole before/after frames within each renderer. The crops enlarge the body samples with nearest-neighbor scaling.

Offscreen fixtures exercise the shared hover paint trigger. Source review confirms native mouse-over and dragging use the same width and ink. The run did not simulate pointer motion or dragging.

## Results

All 24 captures are 1920 × 900. The WPF base and candidate receipts are `c9071ff6c29d421eb7250d1d22da09a4` and `745f4f057e254cbe88d1347836138a8d`. All six egui base-to-candidate pairs have identical pixels, regions, and anchors. Both WPF idle pairs have identical pixels, and all six WPF pairs have identical regions and anchors.

In each theme, the WPF sidebar hover changes exactly 1,800 pixels in the two columns at x278–279, across the full height. The WPF dock hover changes exactly 1,720 pixels in the two columns at x1618–1619 from y40 down. The other divider stays one rule-colored column. The WPF hover ink changes from accent to focus. In dark, the rule is `#2E333D` and focus `#C9CED6`. In light, the rule is `#DADDE3` and focus `#3A4050`. Egui paints the same inks and widths, one pixel to the right. Width comes from the solid body columns because the WPF sidebar anchor describes a one-DIP placeholder.

`states.tsv` records whole-frame idle-to-hover differences inside a revision. It includes changes elsewhere in the independently rendered egui poses. The same-pose before/after comparisons in `pixels.tsv` are exact. This scoped verification required no changes to the owner product commit.
