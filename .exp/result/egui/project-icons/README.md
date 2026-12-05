# Project icons — egui visual evidence

Source commit: `284b73bb482ace82322cba4cd1e08653d6cb97a6` (experimental project-icons Arch integration).

16 synthetic Fleet demo screenshots and matching anchor exports: sidebar, collapsed strip, Settings Projects and narrow Settings, in dark/light at 1× and 2×. Settings 1200×800, narrow 390×800, strip 1200×650; 2× doubles physical pixels.

Captured the newly compiled experimental binary with isolated private HOME/XDG/YAAC paths, software Vulkan, no live hub or provider:
```
yaac --demo fleet --offscreen --screenshots <isolated-output> --only project-icons-sidebar,project-icons-strip,project-icons-settings,project-icons-settings-narrow,project-icons-sidebar@2x,project-icons-strip@2x,project-icons-settings@2x,project-icons-settings-narrow@2x
```

Visual review confirmed art and neutral monograms in Settings and placements, aligned target header actions, and narrow rows wrapping without horizontal viewport drift. The eight Settings anchor exports were checked for pairwise project-hit overlaps and overlap with the Settings scrollbar: zero overlaps. No live installation/configuration, network target, or paid generation was used.
