# Isolated Files tree correction

Renderer `98fc647a` cherry-picks `9f8b96a6` onto `dc70f419`. The Windows controller is reused from `a81a14fa`. This checkout excludes the Hubs changes. The source and package checksums are recorded alongside the capture receipt.

Both themes at `dc70f419` had 26 diagnostic and strict Files tree residuals from a uniform 2 DIP vertical offset. Both themes on the corrected package have zero diagnostic and strict Files tree residuals. Whole-frame paint remains 20.88% dark and 21.14% light. Narrow scrolled tabs improve from six to one diagnostic residual per theme. The remaining diagnostic row is the missing horizontal scrollbar thumb.

Guarded job `1a945cbd3d994fd9b7497a48afa9f46f` reproduces Tab and Shift+Tab between the actual app.rs button and its Git action in both themes. The probe plan begins at Collapse all because the protocol does not accept slash-containing paths in its input allowlist. The events include the actual slash-containing Git ID and app.rs button name. The supplied verify.py checks both directions and the stable foreground HWND. The retake covers the previously verified adjacent controls. Broader reverse traversal across rows remains a separate check.
