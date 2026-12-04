# Newest-only split turn opening review

Product branch `exp/wpf-opening-partial-turn`, based directly on `fa4436a9`. The measured
product code is `6d52e13e`. Product head `8337389c` adds only headless test setup corrections.
The measurement builds used baseline evidence `e9cf95eb` and candidate evidence `4d2c2e27`.
Both clients and the isolated fixture advertised build `0.1.0+91087`. The product commits
contain no measurement hooks.

The fixture contains one turn with a prompt, 72 tool results of about 8 KiB each, and a final
reply. The 64 KiB page cap cuts the newest turn itself. The existing serial performance
adapter launched a disposable hub for each pair, then opened the same thread in WPF on the
Windows capture VM and in egui on Arch with private Xvfb. Both clients used fresh profiles.
The only remote endpoint was on Arch's libvirt bridge with the configured host and guest peers.

The baseline waited for the full turn. Both candidates assert that **Earlier in this turn…**
and the final reply intersect the viewport at the first frame that paints the reply. WPF
records in `CompositionTarget.Rendering` after layout. egui records in the Glow paint
callback. The counters include compact serialized `thread/read` results in the measured
frame and exclude RPC envelopes. UI CPU is renderer-thread user plus kernel time. The WPF
controller runs separately. The measurements describe renderer-side paint boundaries
without measuring monitor scan-out.

## Medians

| Variant | Renderer | Pages | Bytes | Wall ms | UI CPU ms |
| --- | --- | ---: | ---: | ---: | ---: |
| Baseline | WPF | 11 | 630,902 | 228.09 | 203.12 |
| Baseline | egui | 11 | 630,902 | 80.15 | 30.46 |
| Candidate | WPF | 1 | 61,500 | 224.59 | 187.50 |
| Candidate | egui | 2 | 122,799 | 32.20 | 18.53 |

## Samples

| Variant | Pair | Adapter job | Renderer | Pages | Bytes | Wall ms | UI CPU ms |
| --- | ---: | --- | --- | ---: | ---: | ---: | ---: |
| Baseline | 1 | `29f2bb92fabb45aababac78db835ea3a` | WPF | 11 | 630,902 | 227.191 | 171.875 |
| Baseline | 1 | `29f2bb92fabb45aababac78db835ea3a` | egui | 11 | 630,902 | 79.938 | 29.845 |
| Baseline | 2 | `0b78bf0e23914808a0377d60d7dd1c79` | WPF | 11 | 630,902 | 223.219 | 218.750 |
| Baseline | 2 | `0b78bf0e23914808a0377d60d7dd1c79` | egui | 11 | 630,902 | 86.771 | 32.716 |
| Baseline | 3 | `106d8cb18268423e9d81864d99fd68f7` | WPF | 11 | 630,902 | 234.954 | 171.875 |
| Baseline | 3 | `106d8cb18268423e9d81864d99fd68f7` | egui | 11 | 630,902 | 78.661 | 29.305 |
| Baseline | 4 | `7f378c9d17394860a49956ba4488042b` | WPF | 11 | 630,902 | 301.924 | 234.375 |
| Baseline | 4 | `7f378c9d17394860a49956ba4488042b` | egui | 11 | 630,902 | 88.556 | 30.646 |
| Baseline | 5 | `cddc10cae84b43e38ca039a228680197` | WPF | 11 | 630,902 | 228.088 | 203.125 |
| Baseline | 5 | `cddc10cae84b43e38ca039a228680197` | egui | 11 | 630,902 | 80.147 | 30.465 |
| Candidate | 1 | `77adece9fbb84a35a66ef3f94b5098d5` | WPF | 1 | 61,500 | 189.730 | 156.250 |
| Candidate | 1 | `77adece9fbb84a35a66ef3f94b5098d5` | egui | 2 | 122,799 | 31.826 | 18.313 |
| Candidate | 2 | `f0873f60f63e4c1eab1e3258908e5f9e` | WPF | 1 | 61,500 | 224.585 | 187.500 |
| Candidate | 2 | `f0873f60f63e4c1eab1e3258908e5f9e` | egui | 2 | 122,799 | 32.549 | 18.531 |
| Candidate | 3 | `2387c2e784684b798aaff4cda05c915e` | WPF | 1 | 61,500 | 231.710 | 203.125 |
| Candidate | 3 | `2387c2e784684b798aaff4cda05c915e` | egui | 2 | 122,799 | 35.678 | 20.385 |
| Candidate | 4 | `52f88024c67d42e5aa9d2581427d2c50` | WPF | 1 | 61,500 | 225.796 | 187.500 |
| Candidate | 4 | `52f88024c67d42e5aa9d2581427d2c50` | egui | 2 | 122,799 | 32.110 | 17.881 |
| Candidate | 5 | `79ab30173d994e5bad5ac6fd4e59ce19` | WPF | 1 | 61,500 | 209.096 | 156.250 |
| Candidate | 5 | `79ab30173d994e5bad5ac6fd4e59ce19` | egui | 2 | 122,799 | 32.200 | 18.600 |

## Implementation and verification

- The first response keeps the original directional cursor and exposes actual suffix items.
  Both renderers display the same edge label. Background continuation pages prepend using
  the existing item identities and update the edge until the turn starts.
- Visible viewports permit one buffer before display. They release the deeper reads with
  their viewport acknowledgement. The controller uses a 750 ms fallback for headless or
  hidden openings. Explicit seeks and copy subscriptions collect whole turns.
- Pending events keep per-item snapshot coverage on retries. A retained cursor and marker
  let the reader retry after an I/O failure. A continuation from another epoch uses the
  existing newest-window refresh. Backfill is distinct from live message arrival counting.
- egui pins the visible activity row and the pixel offset into that row while a prefix
  grows in the same run. Expanded groups re-key to the new first item and selection
  endpoints stay tied to item identity. WPF uses its existing native row pin and maps a
  renamed group via the last member.

Review these seams in `client.rs::on_history_page`, `transcript.rs::prepend_opening_history`,
`activity.rs::rebase_open_runs`, the egui transcript's activity run pin, and the WPF
transcript's first viewport acknowledgement. The targeted regression
`prepending_to_an_expanded_run_keeps_the_visible_row_at_its_pixel_offset` checks the old
and new viewport positions of the same item after ten activity rows are prepended.

On Arch, `cargo test --locked -j4 -p yaac-core --lib --test reducers` at `b6b8e1bd`
passed 278 unit tests and 10 reducer tests. The egui viewport regression passed at
`8337389c`. All 28 tests in the egui thread and WPF transcript projection groups passed
in the same compiled test binary.

## Reproduction

Build `4d2c2e27` and `e9cf95eb` with `YAAC_BUILD_ID=91087` using the shared Arch build
lock. Build the single-turn fixture from `4d2c2e27` with
`cargo build --release --locked -j4 -p yaac-hub --example yaac-chat-open-fixture`.
For each client build, point the approved adapter at its WPF package and Arch executable,
using that same fixture binary and the private Xvfb build.

```sh
control.py performance --package WINDOWS_PACKAGE --arch-yaac ARCH_EXECUTABLE \
  --fixture-server SINGLE_TURN_FIXTURE --xvfb PRIVATE_XVFB --output NEW_RECEIPT_DIRECTORY
```

## Input hashes

| Input | SHA-256 |
| --- | --- |
| Baseline WPF controller | `1e90bd4a5abc633228c5389ab44ef2166510c8101db12f5e2944dc114305b2bb` |
| Baseline WPF renderer DLL | `c5fe8e803dc669d6c8266704bbfc1163dcc3aa6af0836db3022e6d24af76728d` |
| Baseline egui | `42b3e1781112c939814d8dd5da41c1b3709f3d88108f9f874b2145ff88b379ee` |
| Candidate WPF controller | `d49ae871924e4dbbba14a6af9518c687b758ffdcd0478f07b1fb0ba5016d9924` |
| Candidate WPF renderer DLL | `ccc4dba8642404bf3d06444739383eb3819b5342c21f78b81e21ad5e2888c66d` |
| Candidate egui | `e1be7c13a6c91a8f7822acdde9333a0a0c7a7e0f652f8739e993228e49d0c98a` |
| Single-turn fixture | `d86a659c2ed19ac557c6874fa0c76460e126f9cfdca9567c741530ebe4c8c2bd` |
