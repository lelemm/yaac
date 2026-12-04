# Combined seven-scope WPF verification

The renderer source is exact `b8d9aa9cbf919bf47f40b8a98872151b9e58bd9d`. The official build helper reused the Inbox worker's exact Windows controller `fd42f03c8d3d650767f2d103e0c38a4d2e22c9c4` after the Rust and build-input diff guard passed. The reused controller SHA-256 is `0e6d89355a704ac717632fbd0d1513778d2758c5c7d83c374209cb98eecbead8`. The package remains in `.wt/wpf-refactors-combined-proof/dist/wpf-capture/b8d9aa9cbf919bf47f40b8a98872151b9e58bd9d`. [Build and package hashes](build/) · [Exact fixture catalogue](scenes.json).

Both fleet starts passed in console session 2 with exit 0. [Fleet receipt and captures](startup/).

The Windows fixture matrix uses the isolated demo session and serialized Arch VM queue. The component references record the approved standalone Windows evidence for Commander, timeline, sender and breadcrumb, dock, message source, diff, and composer. The older raw dock captures also provide a full-frame pixel reference for the two scenes whose sender or composer archive publishes a comparison crop. [Reference provenance](reference/references.json).

The comparison retains signed absolute coordinate deltas. Geometry and region deltas strictly below 1 DIP count as matching. Text differences through 2 DIP match. Missing or added rectangles are reported separately. The pixel comparison uses decoded RGB and records both the full frame and a crop enclosing the scoped visual rectangles.

## Combined results

All 16 matrix captures passed with empty controller and renderer stderr. The scoped comparison has 714 visual, hit, text and region entries, including the separate source-only and integrated transcript comparisons. Of these, 636 match exactly and 78 are scored differences. Every scoped anchor and region is present on both sides. [Matrix receipt](matrix/receipt.json) · [Raw and scored geometry](geometry.tsv) · [Decoded RGB comparison](paint.json).

| Scope | Combined observations in dark and light |
| --- | --- |
| Commander | All 140 entries and the scoped RGB crop match the verified Commander package. The whole-frame changes lie outside the Commander crop. |
| Grouped timeline | The rail, cells, chooser and scoped RGB crop match the timeline component archive. |
| Compaction at 960 and 1280 | The shared breadcrumb moves the transcript viewport and rail top from y93 to y88 and y121 to y116 respectively, with the same bottoms. The recentered cell and both hollow marks move 3 DIP up. At 1280 the visible compaction rows and their captions move 5 DIP up with the viewport. Sizes and presence match. |
| Sender and dock | Sender, breadcrumb and viewport anchors match the combined sender reference. Dock anchors and the dock RGB crop match the keyboard component capture. |
| Message source | The source control and row match both earlier captures. The standalone source reference has the old x348 rail and 864 DIP transcript width. Combined places the rail at x280 and uses the 1000 DIP chat width. The integrated `f8d6e19a` source and rail comparison matches all 52 entries and its scoped RGB crop exactly. |
| Split diff | All 182 pane and divider entries and the scoped diff RGB crop match the production component capture. |
| Narrow composer | All 48 composer and action entries match the composer component reference. The older raw dock frame captures the previous composer arrangement. The composer archive provides its updated paint as a comparison crop. |

No unexplained scoped regressions appeared in this matrix. The #08 and #10 owners ran their own native checks. The optional additional dock or narrow composer run was deferred while other refactor jobs held or waited on the VM lock.
