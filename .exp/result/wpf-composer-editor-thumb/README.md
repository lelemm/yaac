# Composer overflow thumb arrangement

Source `8a85e4172966425496e1b799a37b8830c5a50273` reuses controller `c3d0aaddd511f3c32692516ab08ff68f1bda01db`. Guarded capture `90e41634fc89476b8bd876f44caf8bbc` covers the bottom-scrolled editor at 720×600 and 1280×900 in both themes, plus the existing short attachment controls. [Reuse build](thumb-build.log) · [Runtime hashes](runtime.tsv) · [Capture receipt](wpf/receipt.json).

The previous track arranged a proportional slot while the thumb template requested a larger minimum. At the bottom, most of the grip extended past the track clip. WPF schedules a scroll thumb from its track geometry and a minimum derived from the vertical scroll button-height resource. The composer now exposes the shared minimum to the native track within the editor’s resources. The one-row layout retains WPF’s smaller platform minimum. Other scroll viewers keep their existing resources. [Upstream Track implementation](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/Track.cs#L538-L605).

The regular track now arranges a 28-DIP slot and exposes the whole grip at the bottom. The 87-DIP viewport and visible end caret remain in all four overflow cases. The first cap proof includes the 66-DIP short draft and 87-DIP five-row cases. [Measurements](measured.tsv) · [Editor cap and native regression evidence](../wpf-composer-editor-cap/README.md).

| Theme | 720 | 1280 |
| --- | --- | --- |
| Dark | [Before/after](dark--720--thumb.png) | [Before/after](dark--1280--thumb.png) |
| Light | [Before/after](light--720--thumb.png) | [Before/after](light--1280--thumb.png) |

The short 540×480 attachment controls keep their one-row setting in both themes. The TextBox hit rectangle is 340×22 DIP and its native scroll presenter is 17 DIP tall. This short draft fits with no vertical bar. The overflowing single-row case was not exercised. [Dark short anchor](wpf/dark--narrow-540x480-attachments.anchors.json) · [Light short anchor](wpf/light--narrow-540x480-attachments.anchors.json).
