# About report native keyboard order

The exact WPF source is `1dc435bee5b3536126e2b53ed058cd5212442064` and the reused controller is `4579857f5fca0b9921d119f68f6395a32782b3fd`. This C# correction follows the shared report's header and body order in the native control tree and uses existing Settings header action sizing.

Native job `0ac0cf840fe8469c8fcf0f4f214ed5f5` passed on the same foreground HWND within each theme. The exact focus path was Copy report → Tab → Report → Shift+Tab → Copy report. Escape closed the report and left the Settings page open. The disabled Show opener has no restored focus in this demo state. Clipboard copy and diagnosis were left untouched.

Paint job `6f7fc29210614772b0172e76bce6400c` returned two opaque, nonblank captures. The report has zero diagnostic deltas and four strict deltas per theme. All four strict entries describe the 0.22 DIP rounding of fact-name widths. Whole-frame RGB change is 3.13% dark and 3.15% light.
