# Render snapping experiment

WPF source base is `78903c21d024f65c0e198d5b73f0805f668aab88`. All variant commits have that direct parent. The base and every variant use the same Windows controller with SHA-256 `ba492eeee856b6ec53cf83b51c04d81115f4b5c377727f6011577aad66db16e1`. The official Arch helper published only WPF code, under the shared build lock. The official capture worker ran the same eight scene and theme combinations for each package under the serial VM lock.

The WPF package uses Windows Desktop 10.0.15. Its inherited default formatting and rendering modes are Ideal and Auto. The existing composer Grayscale subtree overrides the rendering mode, including in the text experiment. The text matrix varies Ideal and Display independently of ClearType and Grayscale. The alias experiment sets `EdgeMode` only on the Commander template focus outline and query divider. [WPF text setting defaults](https://github.com/dotnet/wpf/blob/v10.0.15/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Media/TextOptions.cs) · [WPF edge mode](https://learn.microsoft.com/en-us/dotnet/api/system.windows.media.renderoptions.edgemode).

The pinned egui binary is from `210f355bb3342cb57857b21726229d8212385724` with SHA-256 `6a8ecc041736e00f30b79297d75ce70e38f76a6281069ce28d6ac5214fbd9df6`. The two Commander inputs per theme are from the verified Commander final archive at `d60f0d88`. The Settings and transcript inputs are from the round 3 baseline archive at `f11ac8bf`. Each pair verifies the same pixel dimensions and reported viewport.

Each variant compares its exact anchor payloads and named regions to the freshly captured WPF base. The report lists each added, missing or changed anchor and the signed WPF–egui text y coordinate distribution by scope. Pixel metrics use decoded RGB without independent fitting or translation. The fixed crops are the pinned Commander outer rectangle, the pinned Settings region, and the base WPF transcript viewport. Full frame results provide a second measure. The focus ring check uses the same Fork row rectangle in both renderers, subtracts the hover RGB frame from the keyboard frame to generate a changed-pixel mask, and compares that mask and its overlap RGB against pinned egui. The prior dark and light mask differences of 8 and 6 pixels are reproduced by the new baseline.

The baseline job `6b41c1787a67448396de0d1cf3227b08` passed all eight captures. It spent 30.603 seconds in the guest and 38.618 seconds in the guarded host command after acquiring the VM lock. Queue and build timestamps are recorded separately in the timeline.

## Results

All 56 fixtures passed. No variant met the retention criteria.

The owner scoring rule counts a shared visual, hit or region rectangle as a residual when any coordinate differs by at least 1 DIP. A shared text rectangle is a residual when any coordinate differs by more than 2 DIP. These counts use the maximum coordinate difference of the raw rectangles. The exact WPF check counts unique changed anchor IDs per capture, including text. Named WPF regions were exactly identical in every capture. The pinned counts use the scene's anchor scope and all shared named regions. The machine-readable report also lists renderer-only keys.

| Variant | Exact WPF anchor changes | Owner geometry/text residuals vs WPF base | Owner geometry/text residuals vs pinned | Fork mask dark/light | Commander keyboard crop mean RGB error, dark/light | Retain |
| --- | ---: | ---: | ---: | ---: | --- | --- |
| Ideal/Auto baseline | 0 | 0/0 | 42/2 | 8/6 | 4.346473 / 4.587964 | Baseline |
| Layout rounding | 54 | 0/0 | 42/10 | 8/6 | 4.344620 / 4.580687 | No |
| Aliased ring and divider | 0 | 0/0 | 42/2 | 40/42 | 4.347964 / 4.589593 | No |
| Ideal/ClearType | 0 | 0/0 | 42/2 | 8/6 | 4.346473 / 4.587964 | No |
| Ideal/Grayscale | 0 | 0/0 | 42/2 | 8/6 | 4.346473 / 4.587964 | No |
| Display/ClearType | 232 | 258/6 | 46/10 | 8/6 | 5.201920 / 5.471097 | No |
| Display/Grayscale | 232 | 258/6 | 46/10 | 8/6 | 5.201920 / 5.471097 | No |

Layout rounding moved shortcut x coordinates and slightly rounded scrollbar thumb lengths. The pinned text residual count rose despite small aggregate paint gains, and individual shortcut crops regressed in both themes. Aliasing changed 129 dark and 130 light pixels in the keyboard frame and increased the mask residual. The hover and other scene frames matched the base exactly.

Ideal and Display each produced pixel-identical ClearType and Grayscale pairs. Both Ideal variants matched the base in the fixed crops. In the full keyboard frames, an Inbox mailbox age outside the Commander crop advanced from 10 to 11 and changed 46 dark and 47 light pixels. Display improved whole scoped RGB error for Settings and transcript but worsened Commander in both poses, and changed geometry above owner tolerance. The available Commander text y deltas stay between −0.20 and +0.60 DIP with median −0.20 DIP across every variant. Settings text y deltas stay between −0.20 and +0.60 DIP with median +0.10 DIP. The sole shared transcript text anchor remains +2.60 DIP. These modes were tested with the offscreen WPF worker and these results describe that capture path.

[Per-fixture measurements](measurements.tsv) · [Exact anchor differences and crop metrics](comparison.json) · [Text mode comparisons](factorial-contrasts.json) · [VM receipts and runtimes](receipts.tsv) · [Queue timeline](timeline.tsv) · [Independent source revisions](variants.tsv).
