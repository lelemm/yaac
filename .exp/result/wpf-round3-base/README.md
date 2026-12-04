# Round 3 baseline

Windows and Linux candidates were built from exact
`2d96f0b17a28d623e1b28f9a0eadcdbf746cc4ce`, whose parents are
`c9f41ad39035d92792330d9910ee85b08883d4bc` and
`210f355bb3342cb57857b21726229d8212385724`. The approved main parent
`210f355b` was rebuilt as the pinned egui reference.
[Windows package hashes](windows-package.sha256).

The 24 common shipped fixtures include five Inbox cases, the Providers
target, the WSL chooser and stopped screen, Window, Appearance limits,
SSH key-file sign-in, Hubs rename, overflow tabs, split diff, two
terminal layouts, two timeline scenes, Discovery, Usage, two approval
scenes and the compact agents cases. The Settings worker confirmed
`settings-appearance@limits` as the applicable fixture. There is no
`49@limits` entry. This baseline keeps Settings fixes after the pinned
combined commit out of scope. The selected scenes are available in both
source catalogues. [Fixture manifest](scenes.tsv).

Windows fixtures used the guarded serial VM queue and the official
`--rust` package. Original PNGs, anchor JSON and receipts are included.
Both egui binaries ran on the same Arch host using Windows demo fixture
data (`--host windows`), isolated profiles, zoom 1 and Lavapipe. Each
egui invocation wrote both themes. Both builds used the shared build
target and serialization lock, four jobs, and no source changes.

## References and scope

The full comparison records dimensions, pixel counts and anchors for
both local egui builds. The WPF geometry table counts shared four-coordinate
visual, hit and text rectangles and named regions, reporting the maximum
absolute coordinate delta. The 2 DIP reporting threshold applies per
coordinate. The detailed JSON lists renderer-only keys separately and the
number of shared rectangles in each family. The focused table uses
only the named component prefixes, so full-window background differences
remain visible in the wider table. Full-frame and same-sized region RGB
differences compare decoded pixels. The side-by-side images preserve the
original content at 1:1 scale, adding labels in a separate header.

[WPF residuals](wpf-residuals.tsv) · [Families](wpf-families.tsv) ·
[Focused rows](wpf-focused.tsv) · [Detailed WPF comparison](wpf-pinned-comparison.json) ·
[Same-host egui comparison](egui-source-comparison.json).

[Arch artifact path manifest](arch-artifact-paths.tsv) ·
[Archive-relative paths](artifact-paths.tsv) ·
[Runtime source and SHA-256 manifest](runtime-manifest.tsv).
Use the anchor sidecars for the exact observed source and WPF rectangles.
The tables identify baseline differences within these fixtures. A zero
shared-anchor count leaves that scoped geometry unverified. The run was
offscreen and does not establish keyboard interaction.

## Measured results

All 48 WPF fixtures completed in eight jobs, with original PNGs and
anchor sidecars in both themes. All 48 frame dimensions match pinned
egui. Of 6,256 common cross-renderer rectangles, the focused and full
tables show where 2 DIP is exceeded. Only the four complete frames for
17@target and 49 have every shared rectangle within 2 DIP. Scoped
terminal, overflow-tab and compact-agent anchors are also within
tolerance. The timeline bar starts at x=348 DIP in WPF against x=280 DIP
in pinned egui. Appearance limits has a 960×600 WPF Settings region
inside the 1280×800 frame. Hubs rename, SSH key-file, WSL chooser,
Inbox nested and long-label cases and sidebar rows have residuals
recorded by exact anchor ID.

All 48 same-host egui frames match approved main in PNG bytes,
decoded RGBA, dimensions, anchors and regions. No source-level egui
change was observed in the selected 24 fixtures.

[Selected dark comparisons](selected-dark.png) ·
[Selected light comparisons](selected-light.png).
