# Refactor 02 inbox fields and table

The shipped egui reference is `f60551cdf60e7111ddbdc6fe366177e2e9729f56`. The delivered WPF renderer is `c43e7aeff8d070ba4f65fbaa05545480a67c8dc6`, using the controller from `b6f6f7e662850197f44f612ceecb6904be40aca9`. Intermediate package `3289955268ae5083f3ca039490ad8c499672c539` reused controller `dc35cb42a9cb9a06bbef61656de0e4716541031f` and added the C# selector-state and editor-height fixes. The frozen laptop transport commit is outside the delivery history.

## egui and shared policy

WSL independently rendered the same 10 ordered scenes in dark and light from the pinned reference and frozen laptop code `6e85abcbe52b569607428abad5a6cda0b9dbb1ce`, which has the same Rust tree as the intermediate package. All 20 frame dimensions, complete anchor dictionaries, dialog crop RGB arrays and whole-frame RGB arrays matched. [Same-invocation result](egui-same-invocation-wsl.tsv).

The command for each executable was `--demo fleet --host windows --screenshots <dir> --only d-inbox-image,d-inbox-inputs,d-inbox-long,d-inbox-long@min,d-inbox-many,d-inbox-many28,d-inbox-many28@min,d-inbox-many@min,d-inbox-nested,d-inbox-table --offscreen --zoom 1` with an isolated `XDG_RUNTIME_DIR` and `LP_NUM_THREADS=2`.

Exact-source Arch builds passed both Windows Rust/.NET publish and Linux egui. The final Linux binary and the pinned Arch binary matched in all 20 complete anchor documents, viewport dimensions, full RGB frames and dialog RGB crops. The isolated egui 0.37 slider proof matched tessellated meshes and clip rectangles for implicit and explicit handle profiles while exercising rest, hover, keyboard focus and pointer press in each theme. WPF inbox tests passed 4/4, egui integrator tests 2/2, and core dialog actions 1/1. [Full-frame comparison](egui-arch/pixels.tsv) · [Slider state proof](egui-slider-state-proof.log).

## Comparison method

Geometry is reported as `[x, y, width, height]` and actual minus reference, in DIP. Use 1 DIP per component as a reporting threshold, with missing comparable anchors shown separately. Pixel counts are unregistered RGB differences for identical-size frames and for the screen-space rectangle enclosing both dialog cards. Small typography antialiasing differences count as pixels. The WPF anchors include additional labels and ink bounds, so WPF-only anchors do not prove a text mismatch. [Baseline measurements](baseline/).

## Action availability review

Core publishes the validation-disabled reason for an inbox action using the current draft. egui treats a blocked action as focusable, draws it muted and suppresses activation. The intermediate WPF build displayed the same reason and tooltip while drawing the action bright and relying on Rust to reject it after invocation.

The delivered build sends ordered, nonblocking field edits over the private controller pipe. The controller updates its shared draft, computes the action policy and echoes the last accepted edit revision. WPF keeps the button in the Tab order, applies the blocked presentation in place, and guards activation until the current revision is acknowledged. Final Rust submission validation remains in place. Frame updates omit draft values and never return the secret input.

[Fixture and keyboard job specification](job-spec.md).

## Intermediate Windows fit

The matched `3289955268ae5083f3ca039490ad8c499672c539` package passed all 20 named scene/theme captures after explicit stream flushing was installed in the capture queue. All viewport dimensions matched, including the three 960 × 600 cases per theme. [PNGs, anchor sidecars, receipts and raw comparisons](intermediate-wpf/).

| Both themes | WPF vs pinned egui |
| --- | --- |
| Image and radio rows | Both radio visual and hit rectangles match exactly. The second row has the paired detail line, and the HTTPS image is represented by its icon and alt link. |
| Table | Card matches at 560 × 404 DIP. The headings, three rows, divider and warning are present. The final migration name breaks after `_to` in WPF and after the preceding underscore in egui. |
| Input form | Environment is 77 × 32 DIP versus 76.72 × 32 DIP, with the same x and a +2 DIP y offset. Numeric field and hit widths differ by 1 DIP with a +2 DIP y offset. Slider visual/hit size is 408 × 26 DIP in both with y −2 DIP. Switch is 200 × 24 versus 200.22 × 24 DIP at y −2 DIP. The initial card is 4 DIP shorter. |
| Nested form | Card is 8 DIP shorter. Repository and branch rows have up to 4 DIP vertical offset. Secret input, label and multi-choice copy appear. |
| Narrow actions | Cards for the three minimum scenes match, and the long action visibly wraps. The Many 28 thumb appears in WPF but is further left and shorter. Its WPF anchor is absent. |

At the 1 DIP reporting threshold, each theme has 69/90 comparable visual, 53/68 hit and 48/68 text rectangles within tolerance. Maximum deltas are 12.2 DIP for visual, 4 DIP for hit and 23.2 DIP for the long action’s measured text height. Both renderers visibly paint two lines on the long action. Comparable text bounds can differ by renderer measurement. The raw rows identify missing egui field-text bounds separately.

Screen-space RGB deltas remain across all 20 captures. Dialog crop changed-pixel counts range from 11,105 to 27,567 in dark and 11,391 to 27,661 in light. Whole-frame counts range from 124,110 to 231,924 in dark and 131,205 to 238,779 in light. The dark inputs crop dropped from 63,685 differing pixels in the initial WPF evidence to 22,504 in this package. This is a geometry and visual comparison with residuals.


## Release-checkpoint Windows observations

The final capture puts the shared outline on the slider thumb, removes the resting platform editor edge and mutes preparation-blocked Deploy in both themes. Centering the validation caption in the action row reduces its vertical residual from −10.2 to −2.2 DIP on Inputs and from −12.2 to −4.2 DIP on Nested. The selector's offscreen focus ring is still absent in WPF. The dark numeric glyph's bright-pixel span starts at x411 versus x397 in egui. WPF forwards its text-box padding to the scroll host, while this editor template also applies padding as a margin. This spacing investigation did not change the delivered build. [WPF text-box visual-tree setup](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/TextBoxBase.cs#L1418-L1445).


The b6 package returned all 20 named WPF scene/theme captures and both legacy fleet startup captures with exit code 0. At 1 DIP, each theme has 69/90 comparable visual bounds, 53/68 hit bounds and 48/68 text bounds within tolerance. Maximum deltas are 8 DIP for visual bounds on the nested card, 4 DIP for hits on nested fields, and 23.2 DIP for the long-label text anchor. Dialog crop differences range from 11,105 to 25,953 pixels in dark and 11,391 to 26,047 in light. Whole-frame ranges are 124,110 to 231,924 dark and 131,205 to 238,779 light. [Final WPF captures and comparisons](final-wpf/) · [Fleet startup](fleet-startup/).

## Native input validation

The actual controller stdio smoke acknowledged selecting Staging and clearing the choice in both themes. Deploy’s shared disabled reason disappeared at revision 1 and returned at revision 2 while the layout stayed the same. [Controller stdio output](inbox-controller-proof.log).

The guarded `6efbb93b8ed94142894a3c4fc6094126` native job used the b6 renderer and controller on the verified foreground HWND in both themes. Escape left the pending dialog open. Enter opened the inner selector, Escape closed it and restored Environment focus, and reopening allowed Down to Production and Up to Staging. Enter chose Staging and restored focus, and Tab reached Replicas. At that point Deploy’s ItemStatus still reported “Choose an environment” in both themes, failing the validation assertion. Subsequent steps in that job did not run. [Native input logs](native/b6-inputs/).


The fixture-only trace recorded the renderer queue and flush, the controller’s receipt and revision 1 write/flush, and the renderer parsing revision 1. It then caught an `ObjectDisposedException` in `TranscriptJson.Same` within `DialogLayoutView.Render`. The old validation element referred to a document owned by the previous frame. The renderer-only lifetime fix takes that element from the cloned dialog snapshot and keeps the same controller binary. [Trace receipt and stderr](native/frame-diagnostic/).

On the b6 package, guarded radio job `7065e91e63704e659cd95b7210596816` passed the focus and key-delivery checks in both themes. Space reached each radio row. Tab and Shift+Tab moved between the two rows with the expected foreground HWND. The queue plan records focus, not UIA SelectionItem state. [Radio logs](native/radio/).


On the corrected renderer, native job `a3422e34df6a42aa8bda8e23ed4284bf` passed 16 key assertions per theme in session 2. The verified foreground HWND stayed the dedicated WPF window for every event. Deploy initially reported “Choose an environment”. Dialog-level Escape kept the pending request open. The selector opened, closed on its own Escape and restored focus. After reopening, Down and Up reached Production and Staging, Enter selected Staging, and the Deploy reason cleared while Tab reached Replicas. Shift+Tab restored Environment focus. Further Tab and Right events reached the slider, its readout and the toggle. Space reached the toggle. [Corrected native input proof](native/validated-inputs/).

Native proof covers focus, selection text, validation status and key delivery. The documented queue cannot enter literal text, use clipboard chords, inspect SelectionItem/Toggle/RangeValue or apply a verified narrow viewport to these inbox scenes. Multiline and disabled-field keyboard behavior, password clipboard treatment, edited-value persistence via Later and reopen, the slider’s exact new value, and checked-state changes remain unverified natively. The fixture plan records those additional checks and the draft PowerShell probe was never executed. The Rust tests cover draft state and submission validation, while the WPF screenshots establish the available resting visual states. [Job specification](job-spec.md).

The corrected renderer’s four Inputs and Nested dark/light retakes kept the full RGB frames, dialog crops and complete anchor documents identical to b6. The other 16 b6 captures cover the unchanged resting visuals. Job `10f15920c2164ac8883c6cedb583901e` returned all four retakes with exit 0. [Retake comparisons](validation-lifetime-retakes.tsv) · [Final renderer publish](validation-lifetime-publish.log).
