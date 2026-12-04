# SSH status group and fixed-zoom Appearance

| Fixture | Diagnostic rows per theme | Whole-frame changed pixels |
| --- | ---: | ---: |
| SSH password | 48 | 5.16–5.17% |
| SSH key file | 43 | 6.64–6.65% |
| Appearance at largest configured text size | 1 | 2.63–2.65% |

SSH status now uses shared marks, normal label ink, and the common line height. The Appearance capture uses the pinned egui reference's fixed 1 px/DIP, while the displayed selection remains the configured maximum. Its remaining diagnostic row is the forced unavailable-reason tooltip. These are offscreen captures and do not measure live font scaling. The Hubs spacing difference recorded in this intermediate egui replay is resolved in the replay at ee550750.
