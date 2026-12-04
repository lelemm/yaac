# Chat-open fixture and audit

Product change is based on combined renderer commit `b8d9aa9c`. It is shared by egui and WPF. The
measurement hooks are separate from product commit `fa4436a9`. The instrumented baseline is
`c94192a6` and the instrumented candidate is `e9cf95eb`. Both clients and the fixture advertise
`0.1.0+91087` on the attach wire.

## Five paired samples per variant

| Renderer and build | Wall ms, median (range) | UI CPU ms, median (range) | History pages reflected at first content | Result bytes |
| --- | ---: | ---: | ---: | ---: |
| WPF baseline | 348.36 (330.95–372.52) | 296.88 (296.88–312.50) | 11 | 654,516 |
| WPF candidate | 328.55 (301.63–328.97) | 312.50 (265.62–312.50) | 1 | 85,072 |
| egui baseline | 90.70 (80.72–100.05) | 34.18 (30.36–34.63) | 11 | 654,516 |
| egui candidate | 31.69 (30.40–33.69) | 18.27 (16.78–19.25) | 2 | 146,517 |

The shared change reduced the pages reflected in the first content frame for both renderers.
Median wall time fell by 6% for WPF and 65% for egui. WPF spent about 300 ms on its UI
thread in each variant. This points to a separate native UI cost in this cold-start fixture.
Scope measurements are needed to attribute that cost to projection application or layout.

[samples.json](samples.json) records the samples in run order with their queue job IDs.
[inputs.json](inputs.json) records the executable and renderer hashes. The diagnostic job
between baseline-03 and candidate-01 mixed the exact Windows candidate with an earlier Arch
build and is excluded. Commissioning attempts without a valid paired record are also excluded.

## Request and render paths

- Selection claims a live view with `thread/subscribe`. A reset calls `thread/read`, newest first,
  with `maxItems: 120` and `wholeTurns: true`. Copy subscriptions use one item extended to the
  boundary. The baseline requested 256 KiB. Both the real daemon and the cache endpoint cap that
  request at 64 KiB. The candidate sends the real target of 64 KiB explicitly.
- The baseline held the first page until its oldest split turn had arrived. Continuations request
  one item extended through that turn. An initial split can therefore delay usable transcript
  content by several separate response round trips even if the page already holds newer complete
  turns. The candidate emits complete recent turns immediately when available and fetches the
  split turn from the published edge as older history. It retains the live end when merging the
  result. A one-turn transcript still waits for that turn. A worker's out-of-turn report, a focus
  seek, copy subscriptions, and live items in the cut portion retain their original reset path.
- The first interactive response includes the full compact prompt index and outstanding
  requests outside its item window. The daemon calculates upload presence for the page. Those
  are fields in the page result, with no separate prompt-index or attachment-content prerequisite
  request. Native image previews are requested independently after their realized elements
  intersect the viewport (`TranscriptImage.RequestWhenVisible`).
- Rust projects the WPF rows and timeline from the current transcript, then compares the
  projection with the previous view. On the pipe, unchanged prompt and timeline values are
  omitted and retained rows use a changed-rows patch with optional order. The initial snapshot
  still sends the full projection. `Controller.ReadAsync` parses the line off the UI dispatcher
  before scheduling `Receive`. `TranscriptView.Render` resolves that projection into row objects
  and synchronizes its observable collection. `TranscriptPanel.MeasureOverride` calculates
  estimated offsets over the loaded rows and explicitly measures only its viewport plus buffer.
  `ArrangeOverride` applies the offsets. None of these renderer steps gates the shared read RPC.
  The measured UI-thread CPU is aggregate and cannot attribute time to these individual steps.

## Fixture and clocks

The checked-in evidence fixture launches the actual hub with a new private SQLite cache and no
enabled targets. It seeds 604 deterministic items, including 256 older prompt/reply turns,
one older turn with 72 approximately 8 KiB tool outputs, and nine short prompt/reply turns at the
tail. The fixture serves generated items and cached metadata from its temporary database.
Both apps connect over TCP attach to the same temporary hub in each pair. The socket only listens on the Arch
libvirt bridge IP, accepts the exact guest and host IPs, and excludes the production attach port.

- `wallMs` is time from dispatch of synthetic chat selection to the first renderer frame with the
  newest reply intersecting the transcript viewport. WPF starts just before sending the ordinary
  sidebar command and ends in `CompositionTarget.Rendering` after arrangement. egui starts just
  before applying the same Open action and ends in the Glow paint callback queued after the
  intersecting reply. Both endpoints are application-side render boundaries. Monitor present,
  compositor scan-out and screenshot generation are outside the interval.
- `uiCpuMs` is user plus kernel CPU time on the renderer UI thread across that same interval,
  from `GetThreadTimes` on Windows and `CLOCK_THREAD_CPUTIME_ID` on Linux. WPF's controller
  runs separately, so its CPU is outside that field while its wall latency is included. On egui the
  UI thread also performs the controller work. Windows CPU counter granularity means a short
  run may show zero even though the thread did work.
- `pages` counts `thread/read` replies handled by the shared controller and reflected in the
  frame by the render boundary. `pageBytes` sums their compact serialized result objects,
  including any page metadata, excluding RPC envelopes and framing. It measures results applied
  to the controller and made available in the latest snapshot observed by the renderer. A
  Rust controller running ahead of the WPF dispatcher can already have handled more results.
  Its lead and reply packets waiting in a socket or pipe were outside this count.
  Evidence builds re-encode each counted result to obtain this size, adding probe work to the
  shared controller. Comparison is between identically instrumented builds.
- WPF runs in the Windows 11 Arch capture VM over the libvirt bridge. egui runs on Arch with
  software OpenGL on a private 1280×800, 96 DPI Xvfb instance and reaches the same bridge endpoint
  locally. Within-renderer candidate/baseline ratios keep this placement fixed. Differences
  between WPF and egui include OS, GPU/driver, and network placement. Each paired job creates a
  fresh fixture database and opens WPF first, then egui against that running hub. Both profiles
  and controller processes are fresh. The host page cache is left intact, so egui can benefit
  from the preceding WPF read of the fixture's files.

## Reproduction

Set `YAAC_BUILD_ID=91087` for all instrumented client builds. Build the Windows evidence refs
with the official locked `yaac-capture-control/build-package.sh WORKTREE --rust`. Build the fixture
with `cargo build --release --locked -j4 -p yaac-hub --example yaac-chat-open-fixture` and
both Linux clients with `cargo build --release --locked -j4 -p yaac-app --bin yaac`.
Use the shared build lock and target directory and preserve each built executable before the
other build overwrites the shared output.

The fixture takes `BIND_IP GUEST_PEER_IP LOCAL_PEER_IP`. Hold stdin open and read
`{"endpoint":"IP:PORT"}` from stdout when ready. Closing stdin shuts it down. The approved serial VM job
starts the fixture, runs both renderers in fresh profiles, collects the single JSON metrics line
for each, and shuts the fixture down. Preserve the exact job receipts and input hashes with
the raw results. The probe dispatches selection in the application and records JSON timings.

```sh
control.py performance --package WINDOWS_PACKAGE --arch-yaac ARCH_BINARY \
  --fixture-server FIXTURE_BINARY --xvfb XVFB --output NEW_DIRECTORY
```

Controller validation ran with `cargo test -j4 -p yaac-core --lib client::` (53 passed) and
`cargo test -j4 -p yaac-core --test reducers` (10 passed).
