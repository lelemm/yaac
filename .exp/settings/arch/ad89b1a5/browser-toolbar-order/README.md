# Shared Browser toolbar focus order

Windows package `ad89b1a56ab192b980b80f1d836ebb71092ffb99` preserves the toolbar's shared leading controls, Address, trailing controls and compact overflow order. Native job `9e16f00ea2ec48228bc10537f20e716f` passed in dark and light. Tab from Address went to Open in browser and Inspect. Shift+Tab returned via Open in browser to Address, with the foreground window unchanged throughout. No toolbar action activated.

The Browser landing regression job `7d72b45bedf6484d95f22d8010b32835` separately passed in both themes. Address traversed through Vite and Python and returned in reverse. Escape released Address focus while keeping the field present.

Paint job `88ca0eb8588a4bc3a894380bd8a48aa1` returned four opaque frames for idle and keyboard-focused wide Browser. Each capture has one diagnostic and one strict delta in the clipped tab-caption text bounds. Exact pane pixels changed by 3.22–3.27% idle and 3.36–3.40% keyboard-focused. The 24 affected egui Browser and pane captures retain identical pixels and anchors to the pinned reference.
