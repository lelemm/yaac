# Full-width Hubs forms

The Add fixture uses the same stacked fields, guidance and action anchors as egui. Its remaining diagnostic rows belong to the Saved hubs heading and the Add button. Rename shares the same field and actions, with a remaining 16 DIP offset on the following row.

| Fixture | Diagnostic rows per theme | Strict rows per theme | Whole-frame changed pixels |
| --- | ---: | ---: | ---: |
| Hubs Add | 4 | 13 | 2.22–2.23% |
| Hubs Rename | 19 | 25 | 2.26–2.28% |

Guarded probes `700a4fd1eb5b45f193bdb521be955cbc` and `0cf2027a3a284abb9bdc40a4ec833242` pass both themes. Enter focuses the initial field, Tab and Shift+Tab traverse the tested controls, and Escape returns focus to the exact opener. The probes neither add nor rename a hub. The egui replay compares 26 matched captures and is identical to the pinned reference.
