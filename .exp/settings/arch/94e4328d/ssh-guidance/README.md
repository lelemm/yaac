# Targets guidance ahead of SSH sign-in

Exact Git and Windows package `94e4328d3885b9ba5718bd023499aed3a979f1cf`. Windows job `4ef84e5da8af4f2d9c1ea4d7b53e8f5d` captured six opaque, nonblank frames. The shared guidance line and gap match egui's existing placement. The legacy WPF minimum treated the SSH guidance as the document's last row before an inline sign-in panel. Removing that minimum fixes the two-DIP displacement on the rows above Password and Key file while preserving the bounds of their forms.

| Scene | Diagnostic deltas per theme | Strict deltas per theme | Exact RGB pixels changed |
| --- | ---: | ---: | ---: |
| Targets rest | 8 | 8 | 3.29–3.32% |
| Password sign-in | 48 → 5 | 50 → 7 | 4.86–4.87% |
| Key file sign-in | 43 → 4 | 45 → 6 | 6.34–6.36% |

Both tolerances count caption anchors exported by WPF alone. The strict sign-in reports also count the one-DIP Show button visual and hit width. Insets, painted glyphs and text still contribute to whole-frame pixel deltas.

The Linux candidate and pinned shipping `f60551cdf60e7111ddbdc6fe366177e2e9729f56` were run on the same host with identical fixture order, isolated profiles, software Vulkan and 1 px/DIP. All 34 Targets, SSH and WSL images were opaque and had identical decoded pixels and anchor JSON.

Password native job `b65c810981e7469da1f5179859ec5c59` and key-file native job `a1e0bda586dc480193311dc611040ea0` passed in both themes on this same package. The guarded traces verify Tab, Shift+Tab and Escape on actual field and action IDs, with the fixture HWND unchanged throughout. Password focus cycled to Show and back. Key-file focus cycled among Key file, Browse… and Passphrase. Escape removed the sign-in controls while keeping Settings open. The plans left values untouched and made no connection.
