# A06 and A08 dock layout

The implementation is based on `78903c21d024f65c0e198d5b73f0805f668aab88`. The WPF-only changes are `afc2a9ab8095822be259affe6ab535a3e7648c2f` and `ebcba83021c4afaed52a29eb6341934bbd1315db`. The official packaging helper verified compatible Rust inputs before reusing the cached controller from the exact base. The package and all Windows runs used the isolated fleet demo and the serial Arch capture queue. [Package SHA-256](windows-package.sha256) · [Fixtures](scenes.tsv).

The Budget duration uses a native WPF button with the shared one-line row height. The two caption baselines retain the shared budget advance. The time button opens the same shared time-limit menu. Spawned-by keeps the descriptor's parent title and destination and uses a WPF button with the Hyperlink automation role and caption-sized bounds. The existing row actions and section ordering remain in place.

The approved egui binary was `210f355bb3342cb57857b21726229d8212385724`, SHA-256 `6a8ecc041736e00f30b79297d75ce70e38f76a6281069ce28d6ac5214fbd9df6`. Its same-host rerender on Arch used isolated XDG directories, the Windows fleet fixture, zoom 1 and Lavapipe. All eight PNG and eight anchor files matched the corresponding Round 3 approved egui controls byte for byte. The WPF patch changes only XAML and C# renderer files. [Approved egui frame and anchor hashes](reference/approved-egui.sha256).

The eight final Windows captures passed in job `181af390b4ed44ca9fff6624b0b3e641`. Both themes produced the same scoped rectangles. Values below are `[x, y, width, height]` in DIP.

| Target | Round 3 WPF visual | Candidate WPF visual and hit | Approved egui visual and hit |
| --- | --- | --- | --- |
| Budget, 02 and 03@from | [997, 99, 178, 14] | [1000, 91, 186, 32] | [1000, 91, 186.03, 32] |
| Spawned-by link, 03@from | [1066, 127, 203, 32] | [1070, 134, 187, 14] | [1068.84, 133, 186, 14] |

Budget text starts at x=1000 DIP and has a 0.4 DIP maximum text-rectangle residual. Link text differs by at most 1.16 DIP and its visual and hit rectangles have the same maximum residual. The Spawned-by section and Siblings section differ by up to 2 DIP in visual geometry. The dock title visual has a separate 88.16 DIP width discrepancy in its anchor because the two renderers record different extents. Its measured text differs by 0.6 DIP. Dock item order matches the Round 3 WPF control in both wide scenes. [Anchor comparison](geometry.tsv) · [Controls](controls.tsv) · [Capture receipt](captures/receipt.json).

The 720×600 chat control matches the Round 3 WPF image in both themes at the decoded RGB level. The 960×600 browser control has Round 3 pixel differences in both themes. At both sizes the initial and final candidate images and agents anchors agree. Both compact scenes display the floating pill, outside the two affected dock controls. [Controls](controls.tsv).

The separately captured exact base also matches the Round 3 WPF control for the four scoped Budget, Spawned-by, parent link and Siblings anchors in 03@from. [Exact-base anchors and receipt](reference/exact-base).

All four native Budget probes passed on the final revision. The budget duration took keyboard focus. Enter, Space, and Shift+F10 opened the time-limit menu, and Escape closed it and restored focus to the duration after each opening. The probe opened and dismissed the menu without selecting a new limit. [Budget traces and receipt](native/budget).

The native sidebar control passed in both themes at a verified 720×600 DIP client size. Its Tab, menu activation, and Escape focus checks matched the established compact proof. [Final compact traces](native/compact) · [Earlier compact control](controls).

The initial parent-link probe found the correct accessible parent title, but Tab from Budget moved to the shell's Add pane button in both themes. The trace stops at that focus assertion. Keyboard traversal and link activation require a separate verification. [Initial parent-link traces](native/tab-before).
