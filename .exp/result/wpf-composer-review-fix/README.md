# Composer hint and wrapped native actions

Windows and Linux candidates were built from `d9ec53981e0d416988030fd7bd62be57b829d99c` under the shared four-job lock. The WPF controls use exact combined source `b8d9aa9cbf919bf47f40b8a98872151b9e58bd9d`. The older B07 report remains at evidence commit `ad243070fc7421a0e6cd4e5818d2971f73853f87`. [Runtime hashes](runtime.tsv) · [Windows build](windows-build.log) · [Linux build](egui-build.log).

## Copy and paint

The shared running-turn hint appears in both Windows themes on the wide and 720 chat action rows, and beside the wrapped picker in the 960 browser split. The previously missing sentence is fully visible in the WPF crops. The exact-base and candidate action and editor rectangles in the standard scenes match. Native font rasterization still differs.

- Wide Usage. [Dark](dark--36@usage.png) · [Light](light--36@usage.png)
- 720 chat. [Dark](dark--narrow-720x600-chat.png) · [Light](light--narrow-720x600-chat.png)
- 960 browser split. [Dark](dark--narrow-960x600-browser.png) · [Light](light--narrow-960x600-browser.png)
- Wrapped enabled synthetic draft at 720×600. [Dark](dark--narrow-720x600-composer-proof.png) · [Light](light--narrow-720x600-composer-proof.png)

All eight candidate captures passed. The geometry table retains raw DIPs for all scoped anchors, with geometry below 1 DIP treated as matching and text through 2 DIP treated as matching. Relative to egui, the existing action rectangles retain several one-DIP horizontal differences and 8-DIP vertical offsets in 720 chat or 4-DIP offsets in the 960 split. The synthetic wrapped case also has a 4-DIP vertical offset. The shared hint has no paired egui text anchor in the archived frames, so its copy and placement were checked in the crops. [Geometry](geometry.tsv) · [WPF wide and compact control receipts](wpf-base/) · [Combined 960 control receipt](wpf-base-split/) · [WPF candidate receipts and raw anchors](wpf-candidate/).

The existing six egui renders match the pinned `210f355b` composer region byte-for-byte in decoded pixels and all six complete anchor sidecars match. Four whole PNGs match. In the dark 720 chat and 960 browser frames, the pane tab icon outside the composer differs by 149 and 148 RGB pixels, respectively. Repeated captures reproduced those icon differences. [egui comparison](egui-comparison.tsv).

## Native keyboard and commands

The exact synthetic proof fixture uses the shared minimum chat width inside a verified 720×600 client. In both captures, Stop, Send now, and Queue are at y446. The 32×32 picker is on the next row at [500, 478, 32, 32]. Each native run verified the same foreground renderer and 720×600 client before every key. Tab crossed from Dictate to the wrapped picker, and Shift+Tab returned through Dictate to Queue. Space on Stop, Send now, Queue, and the picker produced exactly four fixed acceptance records, in that order, in each theme. The scene routes the four converted actions to an inert controller recorder. It opens no picker and performs no send or stop. [Native plan](native-plan.json) · [Receipts, traces, and fixed acceptance records](native/).

The first proof-scene capture stopped before native input because its guard omitted the local timeline viewport measurement. The retake admits that layout measurement while retaining the inert action recorder. [Initial diagnostics](initial-proof-diagnostic/).
