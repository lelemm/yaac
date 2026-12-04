# B04 Discovery disclosure bounds

The candidate limits the disclosure to the shared row height and leaves the shared space before the discovered-sessions button. The reported visual rectangle remains the full group header. The group hit rectangle is measured from the disclosure button when that group has the discovered-sessions button.

- Baseline source `2d96f0b17a28d623e1b28f9a0eadcdbf746cc4ce` and evidence `f11ac8bf153b58e7774149c7d31b9abe11360569`.
- Terra source `68d0672fa4d9f3bb76c3d262b1ba1b9ec35922c8`. Integration source `b0713e4a5f9fd5c63b7a146147f77ddaa20fe7d4`.
- Pinned egui source `210f355bb3342cb57857b21726229d8212385724`. Binary SHA-256 `6a8ecc041736e00f30b79297d75ce70e38f76a6281069ce28d6ac5214fbd9df6`.
- The Arch .NET publish reused the exact baseline controller. Controller SHA-256 `91b7f8c81a97b3511bc4b029c5fd6264da18bdcb636902075f254f349df2afad`. Candidate renderer DLL SHA-256 `7f579564d1eb92d5c61e6e50ba9a4298a9115569581e6c9ada44caeb20704e9b`.

The [capture receipt](after/receipt.json) records four passing fixtures. The [unrounded anchors](anchors.tsv) show eight fewer group rectangles outside 2 DIP, from 22 to 14, with no new rectangles over the threshold. Each changed hit was within 0.66 DIP of pinned egui. The full-row visual and badge hit rectangles stayed in place. In Discovery, pixel changes are confined to the truncation at the ends of the two long titles. The Usage frames have identical decoded RGB.

| Scene | Group | Before width | After width | Pinned egui width |
| --- | --- | ---: | ---: | ---: |
| Discovery long | Portal API | 264 | 150 | 150.41 |
| Discovery long | Experiments | 264 | 157 | 157.41 |
| Discovery long | SDK | 264 | 152 | 152.66 |
| Usage | yaac | 424 | 317 | 317.41 |

The tables apply to both themes. Raw PNGs and original anchor sidecars are in `before/`, `after/`, and `pinned/`. Cropped comparisons at capture scale are in `comparisons/`. [Pixel comparison](pixels.tsv).

Headers without the discovered-sessions button retain the existing capture and interaction paths. Their captured hit refers to the full header grid, while the separate toggle occupies the first column; native pointer coverage in the second column remains a separate layout and event-routing finding.

The native keyboard traces prove both named disclosures are reachable and the eye is a separate Tab stop. Enter collapses and Space reopens, with focus retained on the disclosure, in both themes for [Discovery long](discovery-keyboard/receipt.json) and [Usage](usage-keyboard/receipt.json). The first dark Usage run sampled the Space event before the accessibility name changed. The [settled dark trace](usage-keyboard-settle/receipt.json) records the expected Collapse name after Space and again after Right. The probe used a synthetic fixture and verified the renderer owned the foreground window before each key. The interaction evidence covers keys and focus. The offscreen evidence measures the actual disclosure Button and badge hit bounds. No pointer input was injected.

The [Windows package hashes](windows-package.sha256) and `SHA256SUMS` preserve the package and capture identities. Windows-generated JSON retains its original CRLF line endings.
