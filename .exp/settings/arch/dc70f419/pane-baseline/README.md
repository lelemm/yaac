# Browser landing, Files, and scrolled tabs

| Fixture | Diagnostic rows per theme | Strict rows per theme | Whole-frame changed pixels |
| --- | ---: | ---: | ---: |
| Browser landing | 0 | 0 | 20.99–21.22% |
| Files | 26 | 26 | 20.89–21.15% |
| Narrow scrolled tabs | 6 | 10 | 23.45–23.77% |

Files residuals are the same 2 DIP offset on the tree and Git controls. The narrow scene differs in which tabs are visible at the capture time and is missing the horizontal scrollbar thumb anchor. Shared chat, title bar and composer paint contribute to whole-frame residuals, as shown by the region records.

## Browser landing keyboard

The exact `dc70f419` package passed guarded job `0ed60709a468434e8b7b4df608873741` in dark and light. Focus went from Address through the Vite and Python server buttons and returned through the same controls with Shift+Tab. Escape released Address focus to the window while keeping Address available, matching egui's Escape handler. The foreground window handle stayed identical at each step. The plan did not navigate to a URL or send typed text.
