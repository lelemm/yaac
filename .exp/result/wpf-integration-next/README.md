# Combined WPF candidate verification

The package uses exact source commit `c9f41ad39035d92792330d9910ee85b08883d4bc` for the Windows controller and renderer. The Arch host built the Windows package with the standard `build-package.sh --rust` and rebuilt Linux egui with default Cargo features and `CARGO_PROFILE_DEV_DEBUG=0 cargo build --locked -p yaac-app --bin yaac`. Both used four Cargo jobs, the shared target and the guarded build lock. [Package hashes and build logs](build/) · [Exact scene catalogue](scenes.json).

## Startup and same-host egui

Both Windows fleet captures exited 0 in console session 2 with empty stderr. [Fleet receipt and captures](startup/).

The combined and pinned egui executables ran on the same Arch host using the [same command and scene order](egui/render.sh) with isolated profiles. Fourteen PNGs and their anchor sidecars matched `f60551cdf60e7111ddbdc6fe366177e2e9729f56` byte for byte. In fixture 34 the approved notices component already moves the Start button from x552.19 to x618.78 DIP. The combined candidate reproduces that change. The dedicated notice invocation used the component's original `--only notice-offline,notice-recovered,notice-result,notice-legacy-stop,34` list. All ten notice PNGs and anchor sidecars matched the approved component archive byte for byte. [Shipping comparison](egui/egui-diff.tsv) · [Notice component comparison](egui/egui-notices-diff.tsv).

## Component baselines

The scoped anchor comparisons use WPF component captures from the following jobs.

| Surface | Component source | Capture job |
| --- | --- | --- |
| Timeline | `fbe2a5ac8485b2af6aa1fd2136b452b2b5e66e64` | `6886e6863fa24945876d86066dea0d1a` |
| Inbox | Renderer `846837585d0108350685cec2843c44df27d0e181`, controller `d052a3f900931337533f1445ada19d08b4b0fa8a` | `48d63e090b674559854b1ed2363d9812` |
| Commander | `6c511390768e394db9a8790af88c40421faaa41d` | `8d22fec7e1d54a10b7e05f5b94d2a34c` |
| Notices | `3fc39335fffb43fd0750c084a87254a63f9951e7` | `56bc4a49ce294c5993ac794c39823972` |
| Settings SSH | `dc70f4196f73fd4b3444b643b0ae7c17edd58b96` | `6b892e0ff33440edaeac26fc05acdaa5` |
| Files pane | `98fc647ab0b4cbb7c3990d01a0d4dd821714469f` | `f7d737d0ce554e04877ade5474da8aad` |

[Component receipts](component-receipts/) · [Reference anchors](component-anchors/).

## Integrated Windows captures

The [Windows fixture job](captures/receipt.json) passed all 16 scene and theme pairs. The [scoped anchor table](wpf-diff.tsv) contains 588 visual, hit, and text rectangles. Every rectangle matches its WPF component capture exactly, and no scoped anchor is missing or added. The comparison uses absolute window coordinates with matched viewport sizes. The existing WPF-to-egui differences in some component reports still apply.

## Guarded native probes

The Commander probe opens from `composer.editor` with Ctrl+Space, focuses `commander.query`, then returns focus to the editor on Escape. Both themes passed. Each observed foreground HWND matched the launched demo window throughout. [Commander plan](commander-open-proof.json) · [Commander traces](commander/).

The Inbox edit proof passed in both themes and preserved each launched fixture's exact foreground HWND. The synthetic repository and multiline notes survived Later and Reopen. The disabled field was skipped, the masked field reported IsPassword, copying it left the clipboard unchanged, and the clipboard was restored. The actions ran in the isolated demo fixture. [Inbox plan](inbox-edit-proof.json) · [Inbox traces](inbox/).
