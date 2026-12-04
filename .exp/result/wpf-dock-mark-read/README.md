# Dock Mark all as read

Source starts at `2a94434b6796a4c9d707bed554369b94514b5cf8`. `8734a6fa51732a4372a8dc57db8e829728f2fecc` adds the shared action and the two fixtures. `9ae0061830fa09ff95e46e8190731e18ca10cd88` adds explicit dock header tab order. The exact Windows package uses the controller from 8734a6fa after the official compatibility guard checks its Rust inputs.

The shared controller supplies the Primary button descriptor and the unread related thread keys. The action occupies a dedicated row in both renderers, so both budget captions use the full available dock width. WPF uses the existing filled primary button style and the stock Button automation peer.

The action goes through the existing `MarkRead` path. The renderer’s `Click` handler emits `agents.markRead` with `floating=false`, and the controller clears the unread flags through one `hub/view/setMany` update. All captures and key steps used the isolated fleet demo.

WPF's stock `ButtonAutomationPeer` exposes `InvokePattern` and routes it to the native button click. The guarded Windows probe directly exercised keyboard activation. UI Automation Invoke was verified against the framework implementation. [WPF ButtonAutomationPeer source](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Automation/Peers/ButtonAutomationPeer.cs).

The final paired captures cover 300 DIP and 240 DIP docks in dark and light. The two stats read “41 of 100 agent turns” and “3 h since you acted (limit 12 h)” in all eight images. At both widths and in both renderers the 128×32 DIP action ends at y=112 and the duration hit starts at y=131. The shared primary plate's dominant RGB is (230, 232, 236) in dark and (26, 29, 35) in light in both renderers. The narrower dock still fits both full captions. Minor font rasterization and corner coverage differences are visible. [Narrow crops, egui left and WPF right](mark-read-narrow-comparison.png) · [Measured headers](headers.tsv) · [Windows capture receipt](wpf/receipt.json).

All four Enter probes and both narrow Space probes passed on the exact final WPF package. Starting at Undock, Tab focused Mark all as read and then the duration. Shift+Tab returned to Mark. Activation cleared the Mark button, kept the budget duration available, and returned focus to Undock. [Enter traces](native/enter) · [Space traces](native/space).

The first standalone controller unit test mixed an indexed worker with a transcript-derived contact that its fixture had yet to hydrate. The follow-up `c98e37d7` changes only the test to use two indexed workers and the same unrelated control. The focused rerun is queued through the common Arch build lock. The native proof above ran the complete synthetic fixture with transcript hydration.
