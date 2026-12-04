# WPF Settings and side pane handoff

## Git

At handoff, local `wpf-parity` is `d92adc60da827b7408d79b352fdb1faa5dde84b5`, which contains the blank-frame capture guard. The latest integrated checkpoint for this scope is `662976ad`. It includes Providers rows `2d42e937`, the Provider model test update `4bcbe710`, and the Settings scrollbar `0a4a9e49`. The private worktree `.wt/wpf-parity-2` is clean.

The only branch pushed in this handoff is `origin/exp/wpf-settings` at `15f9f81281df8fbcea35cd95dbdba33c6210aab4`. Integrate the following commits over the current `wpf-parity`.

| Private commit | Change | Evidence still required |
| --- | --- | --- |
| `98be10ac` | Shared Provider Add instance fields, order, copy and metrics. Projects the attention sections through the shared Settings row geometry. Uses projected order for native Tab traversal. | All 14 rebuilt egui Provider images had identical decoded pixels and anchor maps to `f60551cd`. WPF reported 30 residual anchor rows across the 14 Provider pairs, with zero for standard and Add in both themes. The locked Windows session produced blank WPF bitmaps. Repeat the painted captures and corrected native Add probe on the VM. |
| `15f9f812` | Shared Skills catalogue column and guidance geometry. The shared column description drives egui and WPF native columns. | Rust and Windows Release builds passed. Regenerate all seven Skills egui scenes in both themes and verify them unchanged. Capture and compare WPF, then exercise the name and Edit actions natively. The editor layout is still open. |

## Evidence

The latest complete painted WPF run is `21b80c8b` versus shipping egui `f60551cd` at 1 px/DIP. All 320 pairs match dimensions. Diagnostic tolerance is 1 DIP for geometry and 2 DIP for text. The strict report uses zero geometry allowance and retains 2 DIP for text. Region pixels, complete native paths, individual residual causes and reviewer sign-off remain open.

| Surface | Fixture and theme pairs | Diagnostic residual rows | Strict residual rows | Evidence |
| --- | ---: | ---: | ---: | --- |
| Settings | 222 | 5,384 | 6,158 | [Comparison](../wpf/parity/settings/comparison.tsv), [strict](../wpf/parity/settings/comparison-strict.tsv), [dark sheet](../wpf/parity/settings/sheet-dark.png), [light sheet](../wpf/parity/settings/sheet-light.png) |
| Side pane and terminal | 98 | 672 | 914 | [Comparison](../wpf/parity/pane/comparison.tsv), [strict](../wpf/parity/pane/comparison-strict.tsv), [dark sheet](../wpf/parity/pane/sheet-dark.png), [light sheet](../wpf/parity/pane/sheet-light.png) |

| Measured change | Pair count | Before | After | Scope |
| --- | ---: | ---: | ---: | --- |
| WSL setup | 28 | 1,550 | 236 | `63fbd8f7`. Shared fields, group spacing and SSH note. |
| Android, Advanced and About | 44 | 1,970 | 1,444 | `a1b9e74f`. Section offsets, fact columns and selectable values. |
| Providers | 14 | 850 | 146 | `2d42e937`. Instance rows, preferences, column reservations, disclosure and selector. |
| Add form and attention sections | 14 | 146 | 30 | `98be10ac`. WPF geometry on the locked session. The rebuilt egui reference is painted and unchanged. |
| Pane toolbar and tab hit targets | 98 | 1,754 | 1,106 | `1c4528dc`. Retake before Browser landing work. |
| Diff mode controls | 14 | 512 | 442 | `209c46f2`. Layout controls and toolbar bounds. |
| Browser landing | 36 | 482 | 246 | `95685e66`. New-tab address and server rows. The combined total of 236 also includes ten already-integrated diff toolbar rows. |
| Terminal toolbar and search text | 32 | 78 | 28 | `1446ec68`. Native glyph and query bounds. |

## Native verification

Passed in both themes before the desktop locked. WSL chooser Enter, Tab, Shift+Tab and nested Escape with opener return. Keyboard shortcut conflict and cancellation. Hubs Add and Rename, field traversal and Escape opener return. Appearance theme and font selection with arrows and Escape. Browser Address and first server Tab and Shift+Tab, Ctrl+L and Escape reset. Files path and Git action Tab and Shift+Tab. Terminal rename, terminal grid context menu, document context menu and Escape dismissal of the terminal paste prompt. Providers target chooser Enter, Down and Escape, instance Enable and Refresh Tab and Shift+Tab, and Model guidance Enter expand and collapse.

The Add instance probe before the focus-order fix passed initial Kind focus, nested Escape and forward traversal in dark mode, then failed reverse Tab from Harness home to Socket. `98be10ac` traverses the projected fields and actions. The session lock prevented both themes of the retest. Repeat the full Add probe on the VM, including Escape restoring Add instance and conditional Home removal after selecting a kind without that capability. Use the demo and avoid submitting any persistent change. The complete Settings and pane native matrices, narrower widths and forced hover and focus remain open.

The last WSL-host checks could not acquire foreground. WPF emitted all-zero bitmaps while still producing geometry JSON. Keep the existing painted sheets until the VM captures succeed. The integrated guard at `d92adc60` detects blank frames.

## Files to copy to Arch

The WSL capture root is `/home/leandro-menezes/yaac-ux-shots`. Keep the same structure on Arch.

| Path relative to the capture root | Contents |
| --- | --- |
| `egui/wpf-parity/f60551cd/settings/` and `egui/wpf-parity/f60551cd/pane/` | Shipping reference PNGs, anchor JSONs and scene manifests. `egui/wpf-parity/0e572d22/` holds earlier historical evidence. |
| `wpf/parity/settings/` and `wpf/parity/pane/` | Published painted captures, TSVs, side-by-side sheets and earlier native probe logs. |
| `notes/wpf-parity-compare.py` and `notes/wpf-parity-inventory.md` | Comparator and status table. The comparator needs Pillow. Set `YAAC_PARITY_SCENES_SOURCE` to the absolute path of `crates/yaac-app/src/screenshot.rs` in the Arch worktree. |
| `.tools/capture-wpf-pipe.py` | WSL capture driver. It takes a Linux controller, Windows renderer executable, output directory and scene IDs, and runs both themes. Adapt its Windows execution to the interactive VM channel. |
| `.tools/wpf-settings-private/native-probe.py` | WSL PowerShell UI Automation scenarios `provider-add`, `providers`, `distro`, `appearance`, `files` and `landing`. Adapt paths and launch commands to the VM. Verify foreground PID before each key send. |
| `.tools/wpf-settings-private/provider-shared-form/egui/` and its sibling `egui.log` | Unchanged egui retake for `98be10ac`. Sibling `settings/` has private geometry JSON and blank bitmaps. Sibling `native-add/` contains the blocked probe outcomes. |
| `.tools/wpf-settings-private/skills-rows/rust-build.log` | Build log for `15f9f812`. Rebuild on Arch for the Skills reference test. |

The portable Windows SDK and the unpacked WSL sysroot are local dependencies. Build the renderer from `tools/wpf-preview/Yaac.WpfPreview.csproj`. Use the no-listener controller pipe setup, Rust `-j4`, and serialized capture and build batches on the VM. Reuse the pinned controller for C#-only changes. Rebuild Rust incrementally for WPF Rust changes. A core change also requires a default-feature egui build and affected egui retakes.

The egui retake command uses `--demo fleet --host windows --offscreen --zoom 1 --screenshots <directory> --only <comma-separated-scenes>`. On WSL it used `LP_NUM_THREADS=2` and the Mesa software Vulkan ICD. From the capture root run `python3 notes/wpf-parity-compare.py --reference-root egui/wpf-parity/f60551cd --reference-commit f60551cd settings pane` to regenerate the reports.

## Next clusters

1. Validate and integrate the two private commits. Recapture Providers with Add open and closed in both themes, then verify the Add keyboard paths. The final recorded scrollbar position closed the diagnostic anchor gap in the locked retake.
2. After verifying the Skills column checkpoint, project the editor's full-width control heights, label and action spacing, activation selector and reveal policy from core. Preserve draft, save and removal behavior and focus through inline and modal levels. Cover long and minimum-height fixtures.
3. Continue Settings by shared cause. Advanced section and diagnostic rows, About update and troubleshooting flows, Keyboard row bounds, and Window selector and menu placement have larger clusters than the remaining isolated controls.
4. The largest pane cluster is diff line-number and sign cells, fold rows and the code viewport. AvalonEdit currently paints approximately 15.3 DIP lines with a hard-coded 108 DIP unified margin. The egui reference uses 20 DIP mono lines and glyph-measured caption cells. Move the line and gutter geometry into shared descriptors and measure the real WPF paint bounds. Follow with narrow tab scrolling and hit widths, compact Browser toolbar thresholds, and hover, focus, paste and menu region pixels.

Apply the owner rule to every checkpoint. Both renderers consume the same core descriptors for metrics, copy and placement policy. WPF retains native binding and unit conversion. Demonstrate unchanged egui fixtures after moving any shared policy.
