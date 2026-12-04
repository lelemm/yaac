# A09 terminal opener capture

The A09 source change adds an automation ID to the existing WPF terminal toggle. The capture code already records identified buttons in the composer control strip, including their hit bounds. The toggle continues to dispatch the existing `toggle-terminal-panel` command.

| Input | Revision |
| --- | --- |
| WPF before and controller source | `2d96f0b17a28d623e1b28f9a0eadcdbf746cc4ce` |
| WPF after source | `4c11727500fd157add81eb34d2a5ddd845c0efd1` |
| Original local Terra change | `1541d59f78637e909e7b5e8741621d1b23c52ab1` |
| Before and pinned capture archive | `f11ac8bf153b58e7774149c7d31b9abe11360569` |
| Pinned egui source | `210f355bb3342cb57857b21726229d8212385724` |

The [comparison data](comparison.json) traces the source paths and SHA-256 digest of each image and anchor file. The raw inputs are under [pinned](pinned/), [before](before/), and [after](after/). The fixture dimensions and viewport come from the original anchor sidecars. The four comparison sheets put pinned egui, WPF before, and WPF after in that order, at original pixel scale.

The official Arch build helper reused the exact cached controller, then published the WPF project. The official capture helper queued four cases in one serial VM job. This change affects only an automation ID and capture metadata. No keyboard or focus behavior was changed or probed in this batch.

Both before/after WPF captures have identical decoded pixels and named regions in all four cases. The only added anchor is `composer.controls.terminal`. In both themes WPF records visual and hit bounds of `[669,370,28,28]` for the open panel and `[669,383,28,28]` for full chat. Pinned egui records `[707.31,368,32,32]` and `[707.31,381.34,32,32]`. Composer placement, control sizing and paint differences remain outside this capture change.

[VM receipt](after/receipt.json) · [Package hashes](package.sha256) · [Dispatch ledger](ledger.tsv).
