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

Projection application is `TranscriptView.Render`, from reading the current view patch
through row synchronization. Timeline is `RenderTimeline`. Measure and arrange are the
custom `TranscriptPanel` overrides. The native measurement pass is the largest observed
scope. The probe leaves native work outside these methods and Rust projection timing
unattributed. The initial ObservableCollection changes and timeline construction occur
within a roughly 7 ms scope. The first experiment targets transcript measurement.

## Existing implementation

The ListBox binds to transcript row data and uses pixel scrolling, `CanContentScroll`,
virtualization, and recycling. Its custom `IScrollInfo` panel estimates row heights and
realizes a viewport plus a half-viewport buffer on each side. It keeps focused containers
when recycling offscreen rows and restores the visible row's offset after measurement.
WPF's control performance guidance recommends container recycling and preserving state
by item. This implementation already follows both patterns. [WPF control performance](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/optimizing-performance-controls) · [ListBox scrolling](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/controls/how-to-improve-the-scrolling-performance-of-a-listbox)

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
