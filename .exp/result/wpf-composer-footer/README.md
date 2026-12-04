# Composer footer and action states

This pass starts from combined source `061cd7e5a15a070ab851410f2b545534ed68209e`. The original B07 placement and native interaction evidence is at `ad243070`, the shared hint and wrapped-row dispatch proof is at `607c51b4`, and the focused editor proof is at `06a8a11a`.

The WPF renderer consumes the same selector key, value, and warning roles as egui. Native accessibility names and selection commands continue to use the action descriptor. Send uses the shared primary variant, bold UI label, and Return codicon. The native composer reuses the same theme roles for regular icon actions and the compact call and recording variants. The playing microphone animation varies the failure-colored halo. The fixed recording capture samples the minimum pulse without opening an audio device.

The five exact footer scenes open the Billing demo thread. The idle pose selects the existing never-asks permission mode, keeps the empty draft and context hidden, selects agents allow, and collapses 18 synthetic running commands. The other poses use a seeded draft. Hover and pressed are renderer-owned visual states. The recording and sample phone controls come from demo data. The WPF controller drops side-effecting commands on these scenes before normal dispatch.

The prior 720-DIP proof fixture still uses its independent inert command sink. It permits the four named actions for proof while checking only the action IDs. The footer fixture and native proof require no hub, real sends, audio, file picker, or process control.

## Paired visual captures

Source `044beb8df2be6aa5548fbccc2c53898e56deb4b9` produced the Windows controller, .NET renderer, and Linux egui comparator. The comparator uses Arch offscreen rendering with `--host windows` at 1×. Windows capture job `2ecf49c5c56d4af9af19fefa7a97d779` passed all 12 dark/light frames. Footer scenes use 1280×900 clients and 800-DIP plates. The separate wrapped diagnostic uses a 720×600 client. [Windows build](windows-build.log) · [egui build](egui-build.log) · [Runtime hashes](runtime.tsv) · [Windows receipt](wpf/receipt.json).

| State | Dark | Light |
| --- | --- | --- |
| Empty, bypass permissions and agents allow | [Pair](dark--idle.png) | [Pair](light--idle.png) |
| Seeded draft, Send enabled | [Pair](dark--ready.png) | [Pair](light--ready.png) |
| Hover on Send, attachment, microphone and call | [Pair](dark--hover.png) | [Pair](light--hover.png) |
| Pressed attachment, microphone and call | [Pair](dark--pressed.png) | [Pair](light--pressed.png) |
| Fixed listening pose | [Pair](dark--recording.png) | [Pair](light--recording.png) |

Both renderers show the muted provider and brighter model without a separator. The effort, mode, and agents keys use secondary ink. The mode warning appears after `mode` in yellow in dark and amber in light, with the normal key and value roles. The boxed terminal glyph comes from the shared icon table. The Send label is bold and its Return hint uses the shared codicon. The disabled, enabled, and hover fills match between renderers in both themes. The native Send button remains disabled on an empty draft and exposes a hit rectangle on the seeded draft.

The regular attachment and microphone fill samples match between renderers in idle, hover, and pressed states in both themes. The compact call uses its faint plate and brighter hover ink. Its hover and pressed were sampled over the composer’s matching faint background. The WPF and egui recording stop centers match at `#EB747E` in dark and `#C33847` in light. The shared halo interior matches at `#623C45` and `#E3B5BC`, with renderer-specific anti-aliasing at the boundary. The recording images show a fixed minimum pulse. Live speech level and the finishing state were not exercised. [RGB and hit data](roles-and-states.tsv) · [State checks](state-verification.tsv) · [Recording line samples](recording-samples.tsv).

The approved `210f355b` egui composer crops have zero changed pixels in the wide, 720 chat, and 960 browser controls in both themes. Four full frames also match exactly. The other two dark frames differ in a small header region outside the composer. The existing wrapped running fixture is pixel-identical to the first same-host pass in both themes. [Control image comparisons](unchanged-egui.tsv).

## Owner-reported violet strip

The owner’s custom-theme crop shows a solid 64×10 `#3C343C` rectangle at crop x=559–622, y=160–169 against a `#3C3836` plate. In the updated stock-theme fixture, the 18 running commands are collapsed, the composer is empty and unfocused, and the selectors display medium effort, bypass permissions and agents allow with no context meter. All 640 pixels at the same plate-relative bottom location are `#1E2128` in dark and `#F3F4F7` in light. The guarded channel accepts the stock dark and light themes, and the current built-in custom palette fixture opens Settings. The strip remains unreproduced and its component unclassified. Diagnosing it needs the owner theme and profile. [Sample rectangle and histograms](roles-and-states.tsv).

## Native focus, wrapping, and dry-run dispatch

Native job `d3fcdd2f7ea042b195b30493d1342419` confirmed the wrapped attachment button follows the Queue row at 720×600 DIP in both themes. The Queue and attachment hit rectangles were `[297,446,88,32]` and `[500,478,32,32]`. Forward and reverse Tab traversed the actual native controls. The seeded draft accepted Stop, Send now, Queue, and Attach in order in the inert sink, which recorded command IDs only. [Key plan](native/wrapped-keys.json) · [Receipts and traces](native/keys/) · [Verified dispatch](native/verified-keys.txt).

Native job `6c468ebf5a364b50ae38acbe29239fc2` captured the editor focused and the attachment button focused in both themes at 720×600 pixels, 720×600 DIP, and 96 DPI. Dark editor fill stayed `#1E2128`, with focus stroke `#C9CED6` only while the editor held focus. Light fill stayed `#F3F4F7`, with focus stroke `#3A4050` only while the editor held focus. [Focused and unfocused client images and metadata](native/focus/) · [Verified native paint](native/verified-focus.txt).
