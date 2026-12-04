# Commander named retakes

The Arch VM used the existing WPF package built from `843972d0b8f80246be418eb947d252cab336f333`. The packaged controller matches the cached executable for that exact source. The complete package file inventory and SHA-256 values in `package-sha256.txt` matched before and after capture. `package-fixture-scenes.json` records the verified package catalogue.

All 20 requested dark and light frames returned valid PNGs and anchors with successful exits. `manifest.json` maps each pair to its receipt, viewport, original hashes, and alpha histogram. PNGs and anchors are the original VM outputs. Every pixel has alpha 254 or 255. The 64@min viewport is 960×600, and the other viewports are 1280×800.

The captured states include the scrolled Commander with Renderer visible, the related-agent search result, the empty query result, and the model substep with its Back control. The disabled-model fixture contains only `menu.item.model.claude/provider`. WPF reports a hit rectangle for that row, so the anchor alone cannot establish disabled activation behavior.

`64@hover` and `64@keyboard` each differ visually from `64`, and their decoded RGB frames are identical to one another within each theme. The other six scene contrasts in the manifest include both themes and the model Back hover. The pinned shipping comparison and native keyboard validation are outside these four capture jobs.
