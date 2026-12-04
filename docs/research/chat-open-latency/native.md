# WPF native chat-open investigation

The five-sample paging comparison measured about 300 ms of WPF UI-thread CPU before first
content even with one history page in the first frame. The .NET-only probe uses the exact
candidate Rust controller and measures synchronous elapsed time in four scopes. The stages
are stopwatch intervals on the dispatcher. They can nest. Timeline, in particular, runs
inside projection application. The figures describe overlapping native scopes within the render interval.

| Cold sample | Wall ms | UI CPU ms | Projection apply ms | Timeline ms | Transcript measure ms | Arrange ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 01 | 322.89 | 281.25 | 7.38 | 1.71 | 173.17 | 15.67 |
| 02 | 303.85 | 296.88 | 7.19 | 1.60 | 165.24 | 14.95 |
| Counted control | 344.34 | 296.88 | 8.54 | 1.86 | 184.64 | 15.50 |

Projection application is `TranscriptView.Render`, from reading the current view patch
through row synchronization. Timeline is `RenderTimeline`. Measure and arrange are the
custom `TranscriptPanel` overrides. The native measurement pass is the largest observed
scope. The probe leaves native work outside these methods and Rust projection timing
unattributed. The initial ObservableCollection changes and timeline construction occur
within a roughly 7 ms scope. The first experiment targets transcript measurement.

## Settled same-process reopen

The warm probe first opened the same chat and waited for the backfill to settle. It used
the normal blank-draft command to leave the chat, then started clocks immediately before
the ordinary sidebar command reopened it. This preserves the process, runtime/JIT state
and controller transcript cache. The preceding cold open is outside each warm interval.
Only the warm WPF result is used here; the egui entry in each diagnostic job is a cold
fixture control. Returning to the thread rebuilds the native row model, now from a
settled controller transcript with more history available than the first cold frame.

| Warm sample | Wall ms | UI CPU ms | Pages | Result bytes | Projection apply ms | Timeline ms | Measure ms | Arrange ms | Realized rows |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 01 | 176.61 | 156.25 | 0 | 0 | 10.80 | 7.01 | 103.59 | 19.51 | 17 |
| 02 | 201.88 | 187.50 | 0 | 0 | 11.26 | 7.37 | 123.08 | 20.96 | 17 |

Warm reopening still spent 104–123 ms measuring native transcript rows with the
history already in the controller. The cold-to-warm comparison changes several caches
together and does not isolate JIT compilation from control and font initialization.

## Viewport-first experiment

This renderer-only variant measures the requested viewport first. It restores the same
half-viewport overscan after the first rendering callback, with a Background dispatcher
operation. The existing anchor and recycling logic still apply to that second layout.
The probe checks that the panel received finite positive dimensions on both axes at
the marker and counts realized ListBox containers after reading the end clocks.

| Cold variants, three runs each | Wall ms, median (range) | UI CPU ms, median | Transcript measure ms, median | Arranged rows counted at marker |
| --- | ---: | ---: | ---: | ---: |
| Original | 322.89 (303.85–344.34) | 296.88 | 173.17 | 17 in the counted run |
| Viewport first | 306.72 (302.81–334.28) | 265.63 | 143.80 | 11 in each run |

The controller and fixture binaries are identical for this diagnostic A/B. Each first
WPF frame reflected one page and 85,072 bytes. The measured layout work went down and
wall ranges overlapped. The prototype schedules one bounded overscan pass after the
marker. Native key probes in both themes kept the initial timeline anchor present, traversed
the rail and prompt group with focus retained, navigated to the latest prompt, and used the
Jump to bottom button. [Rail probe](native-probes/rail/receipt.json) · [Jump probe](native-probes/jump/receipt.json)

The results cover work up to first content. Completion time and per-chunk
buffer measurements remain a separate experiment.

## Representative-row controls

A second synthetic fixture adds a compact command summary and a fenced code reply near
the newest messages. The newest prompt and reply contain identical short mixed-script
text to compare the plain and rich native paths. The phase-and-count build passed on this
fixture with 331.11 ms wall, 312.50 ms UI CPU, 190.53 ms panel measure, 17 realized rows,
and one reflected page of 85,304 bytes. This is a fixture control and differs from the
input used in the viewport-first table.

The row probe counts panel requests to measure a container separately from actual
`TranscriptRowView.MeasureOverride` invocations. Multiple requests can reuse WPF's
valid measurement. It records the number of distinct row model instances, inclusive
row time, nested `TranscriptText.MeasureOverride` time and editor creation time.
Editor creation can run during container preparation, outside the row override.
The visual count and maximum depth describe the realized ListBox container after the
marker. The Run count describes the rich editor's document structure. The timings
include any font fallback during native text measurement but cannot isolate that
work. Each category represents one deliberately placed fixture row.

The first row-instrumented Windows run exited with status 1 before the capture worker
could validate its timing fields. The egui half completed. Windows stdout and stderr
are discarded by the serial fixture runner, leaving no diagnostic beyond exit status.

The probe succeeded after switching the Run count from TextPointer traversal to the
FlowDocument logical tree. The successful retry measured 343.29 ms wall, 281.25 ms UI
CPU, 172.06 ms panel measure, and 17 realized rows. Its first frame reflected one page
and 85,304 bytes.

| Representative row | Requests / actual overrides / unique rows | Row ms | Text ms | Editor setup ms | Visuals / maximum depth / Runs |
| --- | ---: | ---: | ---: | ---: | ---: |
| User bubble, plain content in RichTextBox | 3 / 3 / 1 | 9.24 | 8.91 | 0.72 | 54 / 28 / 1 |
| Collapsed Worked | 3 / 3 / 1 | 0.89 | 0 | 0 | 52 / 16 / 0 |
| Markdown reply | 3 / 3 / 1 | 2.49 | 2.25 | 0.71 | 51 / 24 / 1 |
| Fenced code reply | 3 / 3 / 1 | 12.16 | 11.90 | 0.78 | 68 / 29 / 17 |

The ordinary user message part takes the markdown path even for plain text. The
`plain` sample key identifies the input content. The RichTextBox Run count verifies
the native control in this build. The single collapsed row contributes less than
1 ms and does not establish the cost of every activity or disclosure shape.

A cold evidence-only variant changed only the synthetic user bubble's text host.
The prompt text, shared wire projection, fixture and row template stayed the same.
Each variant measured the bubble three times, realized 17 rows, and reflected one
page of 85,304 bytes at first paint.

| Bubble host, one cold run each | Row ms | Text ms | Editor setup ms | Visuals / maximum depth / Runs | Window wall ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| RichTextBox | 9.24 | 8.91 | 0.72 | 54 / 28 / 1 | 343.29 |
| TextBox | 9.59 | 9.17 | 0.43 | 47 / 22 / 0 | 361.97 |

The TextBox used fewer visuals and had cheaper editor construction in this sample.
The measured layout interval did not improve.

The first settled reopen on the representative-row fixture measured all four rows
five times each with no reads. Inclusive row totals were 5.25 ms for the user bubble,
1.44 ms for Worked, 4.52 ms for the Markdown reply and 12.11 ms for the code reply.
The panel scope was 145.52 ms with the same 17 realized rows. This is a separate
same-process measurement with more history present, as described above.

## Profile on the newer combined base

The older transcript used an Auto scrollbar in an Auto-width column. WPF's
ScrollViewer first measures with the Auto scrollbar collapsed. It invalidates
and measures the template again if the content overflows. The horizontal
scrollbar is disabled here. On the newer combined base `6ca6cd86`, the transcript
already reserves its scrollbar column. The chat uses a star-height row and an
explicit reading-column width. [WPF ScrollViewer layout source](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ScrollViewer.cs#L1053-L1166)

Both cold samples on the earlier base measured all four representative rows three
times each. The valid newer-combined cold profile measured each once. The latter
asserted that the observed row measure widths were positive and finite, remained
within 0.001 DIP for each row, and paired with unconstrained height for natural
wrapping. It reflected one page and 85,304 bytes in WPF and realized 17 rows.
The WPF marker measured 290.49 ms wall, 250.00 ms UI CPU and 154.21 ms panel
measure. The paired Arch egui marker measured 33.54 ms wall. The combined base
contains several other rendering changes, so this sample does not isolate the
change in total latency to the reserved column.

| Newer combined representative row | Requests / actual overrides / unique rows | Row ms | Text ms | Editor setup ms |
| --- | ---: | ---: | ---: | ---: |
| User bubble, RichTextBox | 1 / 1 / 1 | 8.46 | 8.24 | 0.71 |
| Collapsed Worked | 1 / 1 / 1 | 0.59 | 0 | 0 |
| Markdown reply | 1 / 1 / 1 | 1.90 | 1.77 | 0.68 |
| Fenced code reply | 1 / 1 / 1 | 7.47 | 7.34 | 0.68 |

The second old-base representative warm run and the second newer-base detailed
profile exited 1 in the Windows fixture before producing a timing record.
The approved worker retained only the exit status. These runs contribute no
Windows measurements.

## Exact bottom viewport and deferred buffer

The current-base candidate is the isolated WPF panel change `2e1a48ef`. On an
ordinary bottom opening, it measures from the newest row toward older rows until
their actual heights fill the viewport. After a rendering callback, it allows up
to three additional older buffer rows in a Background dispatcher operation,
until it reaches the same half-viewport overscan as before. Explicit pinned
history keeps the existing layout path. Pending work retains neither row objects
nor geometry snapshots. Item list changes, explicit pin changes, resize, hiding
and unload cancel the pending callback or operation.

| Detailed cold smoke, one run each | Wall ms | UI CPU ms | Panel measure ms | Arrange ms | Realized rows | Reflected pages / bytes |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Current base | 290.49 | 250.00 | 154.21 | 13.18 | 17 | 1 / 85,304 |
| Exact bottom viewport | 262.97 | 234.38 | 127.23 | 8.06 | 8 | 1 / 85,304 |

Each sampled row still measured once and passed the same width guard. In the
candidate's reversed realization order, the newest Markdown reply's nested text
measure was 42.06 ms. It was 1.77 ms in the original sample, when other editors
were measured before it. The user bubble's nested text measure fell from 8.24
to 2.28 ms. These are order-sensitive local intervals; they do not isolate the
cost of JIT, font fallback, or the native editor template.

For the controlled A/B matrix, the evidence commits `805434b0` and `7758c219`
differ only by the panel change. Both reuse the Rust controller
`2e68ceff` and use its Arch binary. The fixture binary is built from
`a8be2e4e` and passed in the approved runner's `yaac-chat-open-fixture` path.
The input SHA-256 values are below. The WPF phase probe stops at first content
and takes the realized count after reading the elapsed and UI CPU clocks.

| Input | SHA-256 |
| --- | --- |
| Windows Rust controller | `4cc492d3b7a9e57d6cb413fd1331da7239fcebb597319987443301e415a65995` |
| Arch egui | `ae7052f88c588be640bad637844340bdcc4fac904165093e384bae7cbd32dc37` |
| Fixture hub | `1ad8ba08866525454da80760afba2f23306e06c227b0c6f75c2a0035bac6e7d3` |

### Five matched cold pairs

The matrix ran WPF in the Windows fixture VM and egui on Arch. Each pair used
one pinned ephemeral fixture endpoint and started a fresh application process
for each renderer, WPF first. Each application used a disposable profile.
System and OS caches were left in their normal state. Attempt 01 ran A then B,
attempt 02 ran B then A, and subsequent attempts alternated in the same manner.
The paused matrix resumed from B01 and preserved the order of valid runs.

| Renderer metric | Baseline median | Exact bottom median |
| --- | ---: | ---: |
| WPF dispatch to first content | 333.01 ms | 284.31 ms |
| WPF UI-thread CPU | 296.88 ms | 250.00 ms |
| WPF panel measure scope | 182.70 ms | 138.82 ms |
| WPF panel arrange scope | 13.51 ms | 9.98 ms |
| WPF realized rows at first content | 17 | 8 |
| WPF reflected read pages / compact result bytes | 1 / 85,304 | 1 / 85,304 |
| Arch egui dispatch to first content | 35.80 ms | 34.85 ms |
| Arch egui UI-thread CPU | 21.40 ms | 21.09 ms |
| Arch egui reflected read pages / compact result bytes | 2 / 146,604 | 2 / 146,604 |

The WPF wall median fell by 48.69 ms, or 14.6%. The baseline range was
329.15–383.64 ms and the candidate range was 255.83–334.24 ms. Every baseline
sample realized 17 rows and every candidate sample realized eight. The Arch
egui binary stayed identical across the comparison. The remaining elapsed
difference includes different renderer, OS and VM costs.

First content is the WPF rendering callback after the newest reply intersects
the viewport, or the egui Glow draw callback after its visible reply is queued.
The clocks start immediately before the ordinary sidebar open dispatch. CPU is
the rendering thread's cumulative CPU difference in that window, excluding
the WPF Rust controller process. Page counts and byte lengths describe
accepted results reflected in the snapshot available at the renderer marker.
The result body is re-serialized to compact JSON for byte counts. Transport
headers and results still in the WPF controller pipe are outside those counts.

[Raw paired samples and renderer hashes](current-viewport-samples.json)

### Buffer completion and keyboard behavior

The separate build `43f451dc` starts its wall and UI CPU clocks at first content
and ends them at the first rendering callback after the scheduled buffer has
arranged. The probe resets the phase totals at the first marker. It checks that
the realized row count increases and that the newest reply moves by less than
1 DIP. One run measured 62.73 ms elapsed, 46.88 ms UI CPU, and 24.14 ms of panel
measurement in that interval. The end frame had 12 realized rows and reflected
one additional page of 61,300 bytes. The corresponding egui timing still starts
at dispatch and ends at first content.

Both native keyboard plans passed in dark and light on the exact-bottom package.
The tests exercised the preserved pinned timeline, prompt navigation and Jump
to bottom in the ordinary demo. [Rail receipt](native-probes/current/rail/receipt.json) · [Jump receipt](native-probes/current/jump/receipt.json)

### Older reply application with steady overscan

The separate probe `26c02e48` uses the reserved-gutter baseline's steady
overscan. It starts immediately before `TranscriptView.Render` applies a
view patch that includes a second accepted page, after the initial reply
was visible with one page. It stops at the next WPF rendering callback
with the reply visible in the arranged viewport. This clock covers renderer
application and layout. Controller computation, the network reply, and the
first-window buffer interval are outside it. Both samples applied one
additional 61,300-byte result. The corresponding egui records still cover
cold sidebar dispatch to first content.

| Sample | Wall ms | UI CPU ms | Projection apply ms | Panel measure ms | Arrange ms | Realized rows at end |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 02 | 19.60 | 15.63 | 2.47 | 6.26 | 0.011 | 12 |
| 03 | 17.15 | 15.63 | 2.42 | 7.51 | 0.009 | 12 |

`TranscriptPanel` recalculates its offset table using estimated or previously
measured heights. Native measurement and realization cover the viewport and
nearby overscan. The remainder of the older rows stay outside that native
window. The steady-overscan interval is an observed cost at the existing
layout policy. The first-window buffer experiment received this same older
reply before its deferred layout finished. The fixture provides no separate
post-settle older reply on that path, so there is no matched comparison with
the integrated variant for this interval. The first strict probe exited 1 and
contributes no Windows timing.

### Separate text-host and activity trials

The ordinary lazy host `7e719d8f` previews plain text and a single supported
paragraph with a TextBlock. It keeps the paragraph's native inline styles and
line height, and promotes to the existing cached editor on hover, keyboard focus,
selection, or a text automation request. It leaves hyperlinks, mini-controls,
inline code and multi-block documents on the existing rich host.

The code variant `34cdd210` adds a native FlowDocumentScrollViewer for the fenced
code example. It keeps the Copy floater and syntax runs during preview. The
row probe counts runs in RichTextBox only, so a viewer reports zero in that
field even while showing syntax. [WPF text controls](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/optimizing-performance-text) · [Flow viewer](https://learn.microsoft.com/en-us/dotnet/api/system.windows.controls.flowdocumentscrollviewer?view=windowsdesktop-10.0)

The isolated Worked variant `c5c8d480` assigns the simple collapsed disclosure
the 28 DIP shared row height, accounting for the native top padding. Its
original disclosure, trimming, and label still measure at the viewport width.
The probe verified the final native row height within 1 DIP of the shared value.

| Variant, one cold sample each | Wall ms | UI CPU ms | Panel measure ms | User row ms | Markdown row ms | Code row ms | Worked row ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Exact viewport | 262.97 | 234.38 | 127.23 | 2.46 | 42.34 | 7.47 | 0.50 |
| Lazy ordinary paragraphs | 247.35 | 203.13 | 114.08 | 0.49 | 8.23 | 40.21 | 0.53 |
| Lazy paragraphs plus code flow viewer | 300.84 | 218.75 | 156.96 | 0.50 | 8.00 | 47.24 | 0.46 |
| Fixed Worked only | 257.19 | 218.75 | 125.32 | 2.42 | 41.56 | 7.12 | 0.64 |

All detailed trials reflected one page of 85,304 bytes and realized eight rows.
The ordinary preview shifted the costly first native RichTextBox measurement
to the code row. The code viewer and the fixed Worked trial show no improvement
in their target scopes. These trials are evidence-only.

In the one-pair settled reopen trial, neither WPF build read a page before first
content. Both realized eight rows. Each representative row received two requests
and one MeasureOverride invocation. The original viewport measured 93.42 ms
wall, 93.75 ms UI CPU and 42.93 ms in panel measure. The lazy paragraph candidate
measured 90.35 ms wall, 62.50 ms UI CPU and 27.87 ms in panel measure. These
single-run wall measurements differ by 3.07 ms. The CPU clock resolution can
report slightly more CPU than the elapsed wall value for a short interval.

The additional lazy validation package `e0ab851a` tested focus or hover
activation, Select All, the native text automation pattern, and desired-size
agreement at three widths after the timing marker. Its Windows process exited 1
with no diagnostic payload. This leaves the lazy preview outside the product
candidate.

The activation-only package `dc9a1df9` passed the keyboard-focus and hover
activation checks. The existing editor received Select All and returned the
complete synthetic text and its native TextPattern. The test raised WPF
events and invoked the routed command in the disposable renderer. An actual
manual drag or screen-reader session was outside the fixture check. The
wrapping-only package `2e4a21e9` also exited 1 in job
`158a16ee168643cd9db01e39121363d5`. Desired-size parity remains unverified.

## Existing implementation

The ListBox binds to transcript row data and uses pixel scrolling, `CanContentScroll`,
virtualization, and recycling. Its custom `IScrollInfo` panel estimates row heights and
realizes a viewport plus a half-viewport buffer on each side. It keeps focused containers
when recycling offscreen rows and restores the visible row's offset after measurement.
WPF's control performance guidance recommends container recycling and preserving state
by item. This implementation already follows both patterns. The ListBox is in a
star-height grid row. The panel uses the available width and height as its viewport, then
calls each row's Measure with that width and unconstrained height, which supplies the
natural wrapped height for the pixel offsets. The two diagnostic scopes combine native
container work, nested text measurement, and the panel's cheap cached/estimated-height
offset pass. [WPF control performance](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/optimizing-performance-controls) · [ListBox scrolling](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/controls/how-to-improve-the-scrolling-performance-of-a-listbox)

Each realized row binds a selectable text control and a row-specific visual tree. Plain
text uses a TextBox and rich markdown uses a RichTextBox with a FlowDocument. The Rust
controller has already prepared markdown block data. The native RichTextBox document
and selection are UI-thread objects. The controller pipe reads and parses `JsonDocument`
off the dispatcher, then sends the resulting view for application. The application has no
typed per-row JSON deserialization step on that path. The shared palette brushes use
bindings to update on theme changes. These brushes need to remain mutable to support live
themes. Static path geometries are already frozen.

## Runtime inspection

The packaged runtime is .NET and WindowsDesktop 10.0.15. The PE CLR managed native header
is absent from `Yaac.WpfPreview.dll`. It has an `RTR\0` signature in the packaged
`WindowsBase.dll`, `PresentationFramework.dll`, and `System.Text.Json.dll`. The package
runtime configuration leaves tiered compilation and dynamic PGO at runtime defaults, and
a source search found zero `ProfileOptimization` calls. A MultiCoreJit profile requires a prior
recorded process and a persistent directory, which differs from the fresh-profile cold test.
Microsoft's ReadyToRun support table lists Linux and macOS targets for the Linux x64 SDK.
A ReadyToRun A/B for win-x64 needs an approved Windows SDK build route. [Runtime compilation settings](https://learn.microsoft.com/en-us/dotnet/core/runtime-config/compilation) · [Dynamic PGO defaults](https://devblogs.microsoft.com/dotnet/performance-improvements-in-net-8/#dynamic-pgo) · [ProfileOptimization](https://learn.microsoft.com/dotnet/api/system.runtime.profileoptimization) · [ReadyToRun targets](https://learn.microsoft.com/en-us/dotnet/core/deploying/ready-to-run#cross-platformarchitecture-restrictions)

[Native timing samples](native-samples.json) · [Main paired matrix](README.md)
