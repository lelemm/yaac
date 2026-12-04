# Hosted Inbox geometry evidence

The renderer source is recorded in [renderer-source.txt](renderer-source.txt). Its exact cached controller and the source branch base are `78903c21d024f65c0e198d5b73f0805f668aab88`. The round-three WPF comparator is `2d96f0b17a28d623e1b28f9a0eadcdbf746cc4ce`. The egui reference is approved main `210f355bb3342cb57857b21726229d8212385724`, rendered on Arch under an isolated synthetic fleet profile. Fresh PNGs and anchor JSON matched the pinned round-three files byte for byte for all five cases in both themes. [Package and reference hashes](package-sha256.txt) · [egui comparison](egui.tsv).

## Replicas and nested fields

The plate and the native editor have separate arranged bounds. The field's full plate uses the shared maximum. Its native editor is inset using the shared input padding and explicitly clears the WPF default padding that TextBoxBase forwards to its ScrollViewer. The text field reserves the shared label gap at the end of its plate, matching the extent contributed by the egui editor scope before the next field block or footer. This adds 4 DIPs to Inputs and 8 DIPs to Nested.

The candidate Nested body is `[384,246,512,332]`. The Source group starts at y246 and is 120 DIPs tall. Its body starts at y270, contains the Repository plate at y290, and ends with the checkbox row at `[384,342,512,24]`. Credentials starts at y382 and is 112 DIPs tall. Its body starts at y406, contains the Token plate at y426 and the caption at `[384,478,512,16]`. The final choices start at y530. These positions explain why the short round-three card shifts the Repository plate down 4 DIPs, keeps the row and Token put, and shifts the final choices and footer up 4 DIPs. [Intermediate rectangles](intermediate.tsv) · [Anchor comparison](geometry.tsv).

## Long action and regression cases

The release action's WPF label spans two arranged lines and now measures 40 DIPs tall. The previous 16.8-DIP anchor measured an unwrapped line. The actual WPF label width is 463.08 DIPs versus 462.31 in egui. The WPF button still measures 504 DIPs wide versus 507 in egui. The measured line fits, the WPF label and surrounding actions did not repaint, and there was no evidence for adding width to the shared action grammar. The visual and hit widths remain the two shared rectangles over 2 DIPs from egui in this case.

The table card remains 560 × 404. The minimum-width action thumb remains `[752,306,4,28]`, with a native scrollbar hit track of `[748,306,12,72]`. Both regression cards have identical RGB to round-three WPF in both themes. [Counts and crop comparisons](focused.tsv) · [WPF captures](wpf/).

## Final field results

In both themes, Replicas has a plate of `[384,359,480,32]` and an actual native editor of `[396,365,456,26]`, exactly matching the egui visual and hit rectangles. The arranged Windows visual hit test resolves `(624,378)` to the editor and leaves `(390,378)` in the painted gutter. The same checks cover Repository and Token inside Nested. The capture is offscreen, so these points establish visual hit ownership using the input visibility filter. The guarded keyboard probes exercise focus in the live Windows console. Physical pointer injection is unverified.

The numeral starts at x397 in both renderers and themes. Its 6 × 10 thresholded ink starts at y368 in WPF and y370 in egui. The exact field rectangles and 2-pixel residual in glyph y are independently measured. Inputs improves from 4/22 to 0/22 comparable rectangles beyond 2 DIPs per theme. Nested improves from 21/26 to 0/26. [Hit test points](hits.tsv) · [Numeral paint](glyph.tsv) · [Comparison counts](focused.tsv).

The WPF paint job `ff9b096a7818482fa67324da447e5840` returned all ten PNG and anchor pairs, with exit 0 for both themes of all five cases. [Receipt](wpf/receipt.json) · [Guarded package build](build-final.log).

## Native controls

Prior validation and edit controls in this branch used renderer `27d94a57c6d6a5ed46d53dd8413196ebe593de77` and the same exact cached controller. In each theme, the selector probe verified Escape, arrow navigation, focus return, the Staging selection, and clearing the Deploy validation message. The synthetic edit probe checked clipboard restoration, masking, disabled-field skip, and both nonsecret values surviving Later and Reopen. [Control traces](native-controls/).

[Annotated comparisons in both themes](compare/). The comparison inputs are the pinned egui captures and the final source-matched WPF job.

## Final native jobs

The exact source-matched package passed the guarded selector and validation plan in both themes, with 16 steps each in job `4c9908abe7cb48b7ba13fe61f199e013`. It also passed all 19 steps per theme in the fixed synthetic edit job `fa76c82f02114ee4981f4b55c2d943ec`. The verified foreground HWND matched every recorded step. Both nonsecret values survived Later and Reopen, the password control reported IsPassword, copying from it left the repository copy intact, and the worker restored the clipboard. The final proof returned identifiers and predicate results for the synthetic edit and secret checks. [Final traces and receipts](native/) · [Native result summary](native.tsv).

The archived Windows JSON uses LF line endings. [Hashes of the original Windows JSON](original-windows-json-sha256.txt).
