# Terminal panel cursor

The renderer now consumes the same fixture cursor focus as egui. The four painted pairs for open and maximised panels have zero diagnostic and strict anchor residuals. The terminal-only region still has 5.63–5.67% changed pixels when open and 5.22–5.25% when maximised. Whole-window values are 20.54–21.16% and 6.26–6.40% respectively. The existing guarded maximise, restore and close probe is archived separately.

The egui replay covers the four terminal pairs and the affected Settings captures. All 24 egui fixture/theme pairs had identical pixels, anchors, regions, and foreground records.
