# Dock keyboard traversal

Source `977608568411ec21cadb0258b075df31337663ca` follows the geometry checkpoint `ebcba83021c4afaed52a29eb6341934bbd1315db`. The failed ListBox navigation experiment at `d0f52892a23f90974f9d6150c3ccd56d17bc3800` is outside the source ancestry. The controller came from `78903c21d024f65c0e198d5b73f0805f668aab88` through the official build-input guard. Windows jobs ran in the serial queue on the isolated fleet demo. [Windows package hashes](windows-package.sha256).

The dock handles Tab only at the boundary between its final available header action and the first visible actionable row. Shift+Tab returns to that header action from the same first row action. The list remains virtualized and the keyboard stops are the actual focusable controls. The rest of the route uses normal WPF traversal.

The [geometry checkpoint](https://github.com/lelemm/yaac/tree/118f34e70488a61103dd39a61ba3fab22113e380/.exp/result/wpf-ref-11-dock-layout) records the earlier Budget and compact native checks and the exact approved egui comparison.

The 03@from keyboard sequence passed in both themes. Tab moved from Budget to the visible link named “Migrate auth module · orchestrator,” Shift+Tab returned to Budget, and Enter on the link switched to the parent. The fixture exposed the parent-only Index worker control after activation and removed the parent link. [Plans](probe-plans) · [Parent traces and receipt](native/parent).

All eight Windows captures passed. Every anchor and region matches the geometry checkpoint. Seven decoded RGB frames match exactly. The remaining difference is inside a 6×9-pixel rectangle at x=928, y=287 in dark 02, outside the dock. Budget hit geometry differs from approved egui by at most 0.03 DIP and the parent link by at most 1.16 DIP. [Capture receipt](captures/receipt.json) · [Frame comparison](geometry-checkpoint-comparison.tsv) · [Geometry](geometry.tsv).

Both 02 fallback probes passed. With no parent link on the root orchestration, Tab moved from Budget to the first visible worker action and Shift+Tab returned to Budget. [Fallback traces and receipt](native/entry).
