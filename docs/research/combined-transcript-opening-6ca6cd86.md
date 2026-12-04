# Combined transcript and Context smoke

Verified Windows controller and WPF renderer built from
`6ca6cd8641a3a2b0e5cbb03dcea781f2b4d6e8f7`. The Arch capture helper took the shared build
lock and used four Cargo jobs. The Windows package advertised build 1. The fixtures ran
through the existing serial Windows VM queue. No product source edits were made.

## Verified behavior

- Timeline scene `100` began with **Jump to bottom** in dark and light. Neither theme
  reported new messages during the probe. Home, Space, Down and Enter reached the first
  prompt with focus returned to Timeline. End and Enter reached the last prompt and
  dismissed the jump control.
- Native Tab reached **Expand turn work**. Space changed it to **Collapse turn work** and
  another Space restored **Expand turn work**, in both themes.
- In both source themes, Tab reached the attributed message and continued to Timeline.
  Shift+Tab returned through the source control. Enter and Space toggled the device
  caption. Paging away removed the recycled source UI Automation control, and paging
  back restored its caption. The unattributed fixture retained the message and exposed no
  attribution control in either theme.

- In both Context probes, Space exposed and hid **YAAC skill catalog** while focus stayed
  on the message's Context toggle.
- All 16 native paint fixtures passed, covering Timeline, attributed, native-origin,
  unattributed and Context variants in dark and light. The pinned `pl17-u` row in scene
  `100` sat 16 DIP below the transcript viewport top in each theme, matching the component
  reference. The Context captures showed the standalone and attached sections on expansion.

## Tests

- `cargo test --locked -j4 -p yaac-core --lib --test reducers` passed 278 core unit tests
  and 10 reducer tests.
- `cargo test --locked -j4 -p yaac-app --lib -- thread::tests wpf::transcript::tests
  seltext::tests --test-threads 1` passed 32 tests.

The [compact receipt](combined-transcript-opening-6ca6cd86.json) records package input
hashes, native traces, capture hashes and selected geometry. The component performance
matrix remains recorded in the separate newest-only opening review.
