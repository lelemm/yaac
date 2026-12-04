# Integrated WPF Settings and pane verification

- WPF controller and renderer source `15226d11e679256f4ddcc60a8549f8a7f1bd6fbb` from `exp/wpf-settings-next`
- Round 3 WPF comparison base `2d96f0b17a28d623e1b28f9a0eadcdbf746cc4ce`
- Same-host Linux egui reference `210f355bb3342cb57857b21726229d8212385724`
- 15 scenarios in both themes, five serial Windows capture jobs, 30 opaque nonblank WPF PNGs
- 30 egui images with identical decoded pixels, anchor maps and region geometry. The custom theme is opt-in in its own fixture; the same pose was already rendered by approved-main egui.

The integrated WPF matches all 30 solo captures exactly inside the evaluated Settings, pane or Terminal crop, with the same diagnostic and strict counts. This comparison involves the component region. Whole-frame numbers are also recorded because unrelated shell rendering can change across integration. The before/after aggregates below use only the seven scenarios captured on both WPF packages and a common pinned egui reference.

| Scenario | Diagnostic rows per theme, base → integrated | Strict rows per theme, base → integrated | Integrated scoped RGB difference |
| --- | ---: | ---: | ---: |
| WSL chooser | 18 → 9 | 19 → 10 | 5.76–5.82% |
| SSH key file | 65 → 4 | 67 → 6 | 6.34–6.36% |
| Hubs Rename | 27 → 0 | 33 → 9 | 2.07–2.09% |
| Appearance limits | 46 → 1 | 46 → 17 | 2.63–2.65% |
| Provider target | 0 → 0 | 10 → 10 | 4.30–4.39% |
| Narrow tab thumb | 1 → 0 | 7 → 8 | 4.65–4.66% |
| Open Terminal panel | 0 → 0 | 0 → 0 | 5.63–5.67% |

On the 14 comparable captures, there are 314 → 28 diagnostic rows and 364 → 120 strict rows. Across all 30 integrated captures, 44 diagnostic and 232 strict rows remain. The narrower thumb still has eight strict rows per theme on the integrated and solo packages. The Browser, Files, terminal search, custom Appearance, About report and compact Targets are scoped retakes against solo receipts without a matching Round 3 capture.

Diagnostic geometry allowance is 1 DIP, strict geometry allowance is zero at 0.01 DIP precision, with a 2 DIP text allowance in both. Missing anchors and absent bounds count as rows. RGB reports use exact decoded pixel differences at 1 px/DIP. Terminal open uses crop (48,410) to (960,587). Search uses (584,458) to (952,498). These crops isolate the component from chat. See the [comparison TSV](comparison.tsv), [anchor details](anchor-details.txt), [side-by-side sheets](side-by-side), and [capture receipts](receipts).

All eight guarded native checks passed on this exact package. WSL verified Enter, Down, Escape, Tab and reverse Tab. SSH verified Key file, Browse, Passphrase and Escape. Browser verified Tab and reverse Tab among Address, Open in browser and Inspect. Terminal verified Enter retaining search focus and Escape restoring terminal grid focus. See [native results](native-results.tsv) and the [probe traces and plans](native). No native interaction at 360×480 is included.

No source was modified during verification. This evidence tests the integrated stack at the stated scope. Exact parity remains open for residual paint, geometry, and cases outside the matrix.
