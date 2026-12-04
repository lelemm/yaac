# WPF integration smoke on 8cac0e5e

Exact product and controller source `8cac0e5ea7560e038af10ae4d57a7a16b8b557a5` from `exp/wpf-refactors-combined`. The Arch build governor passed before and after acquisition of the shared build lock. The official helper rebuilt the Rust Windows controller with four jobs and published the .NET renderer. [Package hashes](package.sha256).

All 12 paired static captures passed in the isolated Arch Windows VM queue. The comparisons use the archived component outputs listed in the [reference manifest](component-reference.tsv).

| Component | Result in both themes |
|---|---|
| P591 long rail and narrow browser split | Rail crops and available page controls match the archived WPF component. The bounded marker windows contain the same cell IDs. |
| 720 composer overflow | The synthetic draft wraps to 38 lines inside a five-row, 87-DIP viewport. The thumb slot is 28 DIP and the caret is visible at the end. Native scroll diagnostics match the archive. |
| Dock Billing row | The row pixels match the archive, including the unread dot, `+2 ~6 -1 ↑1` metadata and PR `#33343`. |
| Fork breadcrumb focus | The title is underlined, with the same title/dot hit checks, hand and I-beam cursors, and selectable caption as the component proof. |
| Sidebar discovery badge focus | The focused badge crop matches the archived pixels. |

[Capture receipt](captures/receipt.json) and [component comparisons](comparison.json). Pixel comparison is scoped to the named component.

Both guarded native plans passed in dark and light. The rail Enter plan paged without moving the transcript, returned focus to the rail at the endpoint, and sought the first and last prompts. The Billing PR plan opened the context menu with Shift+F10, moved focus to “Also from this branch” with End, and returned focus to `#33343` on Escape. [Rail probe](native-pages/receipt.json) and [Billing probe](native-dock/receipt.json).
