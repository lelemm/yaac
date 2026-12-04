# Shared Appearance theme selector layout

Paint job `e9e183221bcf411e83acc573ce27bb3a` used exact package `6b8a5459b4168aadc508af3d4f4f8f76ef41e907`. Appearance themes share the menu edge and text-dependent sizing. Its surface aligns to x882. Native layout rounds 169.78 DIP to 170 DIP. Diagnostic deltas fell from 13 to zero per theme and strict deltas from 29 to 25. Whole-frame RGB changes are 2.51% dark and 2.57% light.

The WSL chooser retake retains the previous 9 diagnostic and 10 strict deltas per theme, and the same 5.76–5.82% whole-frame RGB change. All 24 affected Linux menu renders have identical decoded pixels and anchor JSON to pinned shipping egui.

In guarded job `d062ee02b3644f3a8bcb65df0aa818d0`, Enter opened the menu, Home focused Follow the system, Down focused Light, and Escape dismissed the menu and restored focus to the theme chooser. Both themes kept their original foreground window handle. No theme was selected.
