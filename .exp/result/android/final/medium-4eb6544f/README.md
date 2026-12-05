# Android medium-width thread list

Source `4eb6544fd8cd4ccbe876237c9a9df9a182ed8539` ran on the disposable tablet at 1440 × 1080 px and 320 dpi, equivalent to 720 × 540 dp. The [receipt](receipt.json) records the APK hash, interaction results and accessibility bounds.

In both themes, opening the full list removes the covered Thread menu from the accessibility tree. A Tab injected through Android keyboard input focuses Close thread list at `[24,48,120,144]` px, the same 48 × 48 dp rectangle matched for the close tap.

Closing the full list restores the same transcript scroll position. The 950 × 410 px transcript crop starting at `(130,230)` is pixel-identical between scene `44` and `44-tap-2` within each theme. Next unseen finished thread in the thread menu opens Release notes.
