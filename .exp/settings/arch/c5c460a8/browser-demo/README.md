# Loaded Browser screenshot fixture

The demo page previously lived in the egui frontend, so WPF displayed Connecting… for the same loaded Browser fixture. Both renderers now consume the shared page colors, text and coordinates. The fixture enters the loaded state without starting a browser or contacting the URL. The running browser's page surface continues to use the existing stream.

Paint job `a6272aeee1bc4215b8b04ba8044b82dd` used exact package `c5c460a8e6e8c57da81a935f8ef1f35a7b9f7961`.

| Scene | Diagnostic deltas per theme | Strict deltas per theme | Exact RGB pane pixels changed |
| --- | ---: | ---: | ---: |
| Browser wide | 1 | 1 | 86.36–86.38% → 3.22–3.27% |
| Browser narrow | 1 | 12 | 86.40–86.43% → 4.05–4.11% |
| Browser full | 2 | 2 | 2.18–2.22% |

The wide and narrow diagnostic residual is the reported width of the clipped tab caption. Full-frame figures include the transcript, sidebar and composer. The 24 affected Browser and pane egui rerenders have identical decoded pixels and anchor JSON to pinned shipping `f60551cd`.

The guarded pre-correction job `2d888d135af84586ae291cbeff79ad47` established that Tab from Address jumped to Add pane in both themes instead of Open in browser. Neither the URL nor any toolbar action was activated. This keyboard discrepancy is tracked separately from the loaded-state paint correction.
