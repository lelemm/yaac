# A01 split diff horizontal extent

Source base `78903c21d024f65c0e198d5b73f0805f668aab88`.
Production source `506ae61026411ee8504598b570e8b292edb52635`.
All Windows packages use the guarded controller built from that exact base.
Controller SHA-256 `ba492eeee856b6ec53cf83b51c04d81115f4b5c377727f6011577aad66db16e1`.
Production renderer DLL SHA-256 `e58f6703f66a31353cd1f6c3f333ce3b5150e5477fc125995a15deb0fa6196ac`.

The official Arch Windows queue captured the synthetic demo in dark and light
for `pane-wide-diff@side`, `pane-wide-diff@fold`, and `pane-wide-diff@expanded`.
The pinned egui binary was built from
`210f355bb3342cb57857b21726229d8212385724`, SHA-256
`6a8ecc041736e00f30b79297d75ce70e38f76a6281069ce28d6ac5214fbd9df6`.
It rendered the same Windows fixture data offscreen on Arch with separate
profile directories and zoom 1. Both split egui PNGs and anchor sidecars
match the Round 3 pinned captures byte for byte.

[Thumb widths and track rectangles](thumb-widths.tsv) report each theme and
pane separately. [Comparison script](compare.py) compares the exact base,
production and pinned egui captures. It checks the split thumb width delta
against 2 DIP and compares the track hit rectangles, document pixels above the
horizontal bar and all diff disclosure and line anchors with the exact WPF base.
It also checks that each of the twelve lines hidden by the unified fold appears
in the expanded fixture and is absent in the collapsed fixture.

The first-pass package at `e654d3af795de6a75efb47630ec1e22ceab36992`
added the gutter to AvalonEdit's native viewport. Both themes rendered split
thumbs of 77.600 and 80.826 DIP. The right track is narrower than its native
text viewport plus gutter. The production calculation uses the track's measured
width and the longest formatted visible row plus gutter, then converts the
ratio to WPF Track viewport units. This preserves the native range,
value, hit region and scroll commands.
[AvalonEdit visible-row measurement](https://github.com/icsharpcode/AvalonEdit/blob/v6.3.1/ICSharpCode.AvalonEdit/Rendering/TextView.cs#L831-L956)
and [WPF native track mapping](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/Track.cs#L541-L605).

[Unified native probe](fold-probe/receipt.json) used the first-pass package
through the standard foreground and process checks. The disclosure name in
both themes changes from Show 12 unchanged lines to Hide 12 unchanged lines
and back on two Space presses. The production diff geometry outside a paired
editor uses the base sizing. The unified stock collapsed track remains 464
DIP wide against 452 DIP in egui.

The exact production split thumbs measure 77.969 and 77.040 DIP in both
themes, against 78.020 and 77.090 DIP in approved egui. The left and right
track hits are [496, 573, 222, 12] and [726, 573, 222, 12], respectively,
matching the WPF base and egui. The six document viewports are pixel-identical
to the exact WPF base above the scrollbar lane. Unified thumbs retain
their base geometry, including the residual −6.420 DIP difference in the
expanded case.

The [initial left keyboard probe](left-probe/receipt.json) used detached
diagnostic source `db58c42429f114234bed8eef291fb5f03ad78789`
(renderer DLL SHA-256 `e2a69c7df6a884dc7a2f1962940211c93f3c789fe405c2068168b49d53ce1891`).
The [instrumentation patch](native-proof.patch) exposes horizontal offset
presence as UI Automation ItemStatus. The five Down presses and End key
retained editor focus in both themes. The End assertion remained at the
start offset, and this probe did not establish horizontal keyboard pan.

The [original right probe](right-probe/receipt.json) confirmed that End
panned the right pane independently in both themes. One Home press left
a positive offset. The [targeted left](left-long-probe/receipt.json) and
[targeted right](right-long-probe/receipt.json) traces used the exact
production source plus the [long-row diagnostic patch](long-proof.patch)
at `d7854538eb15d2a55205466e983d7e7871dd051b`, with DLL SHA-256
`8ce21aab6bf2e730b69070c4814918c64b5736919c72ec249064d17eb683480b`.
It initializes each caret on its longest synthetic row and exposes whether
the native offset is positive. The right End checks passed in both themes.
The right Home checks and the left End checks failed again. The original
foreground traces retain these outcomes.

## Paired native scroll command comparison

The same temporary capture instrumentation ran on exact base
`1e5dcf7dc900ebd88a6c6c99f7fc070834810888` (DLL SHA-256
`0516e41a8652f2337b1408fdb5148dff1088a902f58e134f29efac19eb667cdb`)
and the production source `6af851a788171324ab4a64e276f27436b8ae28ec`
(DLL SHA-256 `5b380d3b7089079da2fad235b5d365f0ce63eae39cf8741bf120ecbe813a1ac2`).
Each package uses the exact 78903c21 controller. The diagnostic calls the
AvalonEdit caret commands on the longest visible row, then maps full thumb
travel through WPF Track and executes the native horizontal offset command.
The base and candidate each passed dark and light capture jobs. See
[base receipt](scroll-base/receipt.json),
[candidate receipt](scroll-candidate/receipt.json) and
[measurements](scroll-comparison.tsv).

In both themes and both builds, End reaches 413.100 DIP on the left and
408.717 DIP on the right. One Home moves to column 5 and leaves a 0.467 DIP
offset in each pane. That measured Home remainder is present at the base.
Full thumb travel independently reaches the same native ranges as End.
The before/after anchors show the thumbs reaching their respective far
track edges. Track hit rectangles, diff row anchors and the panned document
pixels are identical across base and candidate. The [comparison script](verify-scroll.py)
checks each result from the original traces and anchor captures.

The routed End command behavior is unchanged at the fixed capture size.
The guarded physical left End trace at the probe window size remains
unresolved. The routed-command capture does not establish whether that
foreground input result also occurs in an exact-base probe window.
