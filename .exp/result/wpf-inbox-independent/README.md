# Integrated WPF Inbox independent replay

The exact renderer and controller source is `fd42f03c8d3d650767f2d103e0c38a4d2e22c9c4` from `exp/wpf-inbox-independent-tip`. The Arch build used the official Windows Rust and .NET package helper under the shared build lock, with four Cargo jobs and host checks before and under the lock. It retained the exact controller in the official controller cache.

The live package is `.wt/wpf-inbox-independent-package/dist/wpf-capture/fd42f03c8d3d650767f2d103e0c38a4d2e22c9c4` on Arch. The SHA-256 of its sorted all-file manifest is `65d885537544f9ec07893a5b945efdc7d2f55428228bdec9e2b015c38e814351`. The controller executable SHA-256 is `0e6d89355a704ac717632fbd0d1513778d2758c5c7d83c374209cb98eecbead8`. [Package manifest](package.sha256) · [Guarded build log](build.log).

The comparator is the WPF component renderer `ccfcf5655c1729cde0ddbbb069fe6ea055c21a11`, captured with controller `78903c21d024f65c0e198d5b73f0805f668aab88` and archived in `89204e3269c60b5629a7eb02eb77c6b74bf4d235`. The replay uses the same five scenes, each in dark and light, and the same two unmodified keyboard plans. The serial Windows queue ran the isolated synthetic demo in the Windows console session.

The comparison uses every `dialog.inbox` anchor and region, the recorded visual hit routing, and RGB equality inside each renderer's Inbox card rectangle. Full-frame RGB changes are recorded separately because they also include changes to the integrated shell. [Comparison](comparison.tsv) · [Scoped geometry differences](geometry-differences.json) · [Native results](native.tsv).

All ten WPF cases passed in job `f1c3c0cc620c476cb22fe43c0787ac2d`. Every scoped anchor, scoped region, and editor routing check replayed exactly against the component. Every Inbox card crop has zero changed RGB pixels. The full frame has 1,002 or 1,003 changed pixels per case, all confined to the underlying composer. [Windows capture receipt and raw captures](wpf/).

Against pinned egui `210f355bb3342cb57857b21726229d8212385724`, visual, hit, and region differences score at 1 DIP or more. Text differences score above 2 DIPs. Each theme has 5/22 scored residuals for Inputs, 5/26 for Nested, 6/15 for Long, 4/15 for Table, and 4/35 for the narrow Many 28 scene. The long action remains 3 DIPs narrower in WPF. All other scored differences are 1 DIP, on Dismiss, Later, or the validation reason. The wrapped Long text measures 40 DIPs in both renderers. Replicas retains its exact plate and hit bounds, and its ink starts two pixels above egui. Physical pointer injection was outside this replay. [Scored egui residuals with raw rectangles](egui-scored-residuals.tsv).

The integrated package passed the original selector and validation plan with 16 steps per theme in job `ebb70b1f6fdf46278d36b43c28c6ac7e`. It passed all 19 synthetic edit steps per theme in job `473cddc8296c4a3aac0ee829ae8e0ad4`. Both jobs retained the same foreground HWND on every recorded step. The edit proof also verified masking, preserved the edited nonsecret values after Later and Reopen, and restored the clipboard. The existing edit result was fetched by job ID after the host-side collection was interrupted. [Native traces and receipts](native/) · [Edit fetch receipt](edit-fetch.log).

The egui positions and typography measurements are observational evidence for reviewers. The results do not create position or typography follow-up work.

Windows JSON in this archive uses LF. [Original JSON SHA-256 checksums](original-windows-json-sha256.txt).
