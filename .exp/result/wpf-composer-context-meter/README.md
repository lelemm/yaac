# Composer context meter

Source `be2eb42d4c739a1b6adf173c7e9ada05d4bb2707` gives the native ProgressBar a rounded track and fill using the shared 64×4 DIP dimensions, 2 DIP corner radius, pressed track and muted fill. The existing percent label, tooltip, automation name and native progress range remain in place. The Rust reference uses the same corner radius from the existing half-height rule. [Build logs](build.log) · [Runtime hashes](runtime.tsv).

Guarded Windows capture `5bb8aee35dd842ae8b023e4c85dc865b` passed both themes at 0%, 38% and 100%. The same-source egui comparator ran on Arch with `--host windows`. At 0% both bars show their full track. At 100% both show their full fill. At 38% the center row sampled 21 WPF and 22 egui solid fill pixels, plus one antialiased transition pixel in each, within the 60 interior pixels sampled. Dark track and fill are `#303540` and `#9AA2AF`. Light values are `#DDE1E7` and `#5B6472`. [Center row samples](rgb.tsv) · [Windows receipt](wpf/receipt.json).

| Theme | Empty | Part full | Full |
| --- | --- | --- | --- |
| Dark | [0%](dark--zero.png) | [38%](dark--mid.png) | [100%](dark--full.png) |
| Light | [0%](light--zero.png) | [38%](light--mid.png) | [100%](light--full.png) |

The meter sits in the footer row below the editor plate. The separate owner-reported violet strip remains unreproduced and its component unclassified. Diagnosing it needs the owner theme and profile.
