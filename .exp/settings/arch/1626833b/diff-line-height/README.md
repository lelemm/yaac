# Native diff line boxes

VM job `c624788958bc493896d683742ba897a5` on source
`1626833be3f5c77c653fa89db36089356cef4f28` captured four diff pairs.
The native boxes now use 20 DIP for code and 28 DIP for folded context.
Unified has zero diagnostic and 54 strict anchor residuals. Side-by-side
has 52 diagnostic and 92 strict residuals, mostly a three-DIP x offset
in the right column. Fold disclosure and raster parity remain open.
Whole-frame changed pixels are 21.15–21.39% unified and 27.52–27.77%
side-by-side. All 14 egui captures matched the pinned same-host reference.

Guarded job `0ae141a6b1cb41ea896b6dc65da5df50` passed in both themes.
The key path navigates the native document with Down and End, opens its
menu with Shift+F10 and restores editor focus with Escape.
