# Native composer editor row cap

The before package is `044beb8df2be6aa5548fbccc2c53898e56deb4b9`. Guarded capture job `a94b10c45fd14a0eb53a640ed39fa1c4` measured the same native WPF editor and scroll host in both themes. The short 720×600 case was 520×66 DIP and the short 1280×900 case was 620×66 DIP. The wide nine-line fenced draft grew both the editor and scroll host to 620×157 DIP, used the whole width with no scroll gutter, and left 537 DIP for the transcript viewport. [Baseline anchors and receipt](baseline/).

WPF clears its internal line-based scroll-viewer constraints when the TextBox has a locally assigned minimum height. The row cap fix moves that minimum into the composer’s local style and leaves the maximum row count based on the existing shared descriptor. It reuses the document scroll style inside the same transparent `PART_ContentHost`. The existing coalesced caret reveal now also runs for ordinary local edits. The markdown layer still paints decorations from the native editor’s wrap, viewport, and scroll measurements. [WPF TextBox source](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/TextBox.cs#L1630-L1664).

The new fixtures contain a single short synthetic line, exactly five synthetic lines, and a long wrapped paragraph plus a 24-line fenced block. The overflow capture places the caret at the end and asks the native editor to scroll to the bottom. The controller admits only paint and geometry updates for these exact demo scenes. No live hub, sends, filesystem interaction, or clipboard mutation is needed.

## Capped, scrolling editor

Windows package `827a4e294ccb0a83e7579f1ca5e0013fe75b9ecf` passed the controller-reuse guard against its exact Rust build `c3d0aaddd511f3c32692516ab08ff68f1bda01db`. The matching Arch egui comparison uses `--host windows` and 1× scale. The Windows VM visual job `28c04a8d8bd846d59c46ae161b0c17ca` passed all 16 frames. [Reuse build](reuse-build.log) · [Runtime hashes](runtime.tsv) · [Receipt and native layout diagnostics](wpf/) · [Same-host reference](egui/).

| Client | Short WPF text viewport | Five-line WPF text viewport | Overflow WPF text viewport | Overflow offset |
| --- | --- | --- | --- | --- |
| 720×600 DIP | 520×66 | 520×87 | 508×87 plus 12 DIP scroll gutter | 574.2 DIP |
| 1280×900 DIP | 620×66 | 620×87 | 608×87 plus 12 DIP scroll gutter | 539.4 DIP |

Both themes gave the same measurements. The long draft laid out to 38 native lines at 720 and 36 at 1280 while keeping the five-row viewport. The scrollbar appears only on overflow and reserves its own gutter. The native caret ends inside the viewport, and the terminal line of the synthetic draft is visible. The transcript viewport matches from exactly five lines to overflowing. For the original wide fenced draft the transcript viewport grew from 537 to 607 DIP. egui’s message row metrics produce a 110-DIP five-line viewport. WPF uses its native line metrics for the same row count. [Native row, caret and offset measurements](editor-states.tsv) · [Dark before/after](dark--before-after.png) · [Light before/after](light--before-after.png).

| Width and theme | Short | At cap | Scrolled overflow |
| --- | --- | --- | --- |
| 720 dark | [Pair](dark--720--short.png) | [Pair](dark--720--cap.png) | [Pair](dark--720--overflow.png) |
| 720 light | [Pair](light--720--short.png) | [Pair](light--720--cap.png) | [Pair](light--720--overflow.png) |
| 1280 dark | [Pair](dark--1280--short.png) | [Pair](dark--1280--cap.png) | [Pair](dark--1280--overflow.png) |
| 1280 light | [Pair](light--1280--short.png) | [Pair](light--1280--cap.png) | [Pair](light--1280--overflow.png) |

The overflow capture places a fixed synthetic draft and moves the existing native caret to its end. The regular text-edit and paste handlers share the deferred caret-reveal path. Live IME, clipboard input and actual file browsing are outside this proof.

## Native regression checks

The 827a4e29 package passed both themes at 720×600 DIP and 96 DPI. The wrapped keyboard probe `baf6d96e804745bbad0c6a342204e6f2` accepted Stop, Send now, Queue and attachment in order in the inert sink. Focus followed the wrapped native tab order. Client capture `1160dadfd49547d0b17b3863571fd498` verified the editor focus stroke and uniform plate fill when focus moved between the editor and attachment button. These controls use the short draft, where the overflow thumb is absent. [Keys](native/keys/) · [Focused and unfocused client images](native/focus/) · [Verified paint](native/verified-focus.txt).
