# Terminal divider and conversation bounds

VM job `3d96c425` used matched source `11beed7a9ac457d91493476c25ff4774d7f2994b`.
The open and maximised panel captures in both themes have zero diagnostic or
strict anchor residuals and zero deltas in all comparable regions. In the open
panel, the chat surface and composer now measure the same as egui. The resize
target overlays the boundary, with a shared six-DIP hit and one-DIP rule.

Whole-frame changed pixels remain 20.57–21.19% in the open panel and 6.29–6.43%
in the maximised panel. The six egui captures from this source were identical
to the pinned same-host reference. Windows native resize and visual review
remain open.
