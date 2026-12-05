# Android revamp captures

The [corrected phone and tablet captures](retake-8899cdf5/README.md) cover
the header, approval reachability, notices, wake card, Related agents, Settings
and Commander. The [medium-width captures](medium-4eb6544f/README.md) cover
thread-list focus, retained chat scroll position and Next unseen finished thread.

## Baseline captures

The x86_64 debug APK was built at `dc026dd73a0e5d92ab03c3a7ee8081ddb9b6ea65`. Its SHA-256 is `5a2e89f84edc6133e15c9e4660a447a3bf57eba6db3b75a2f4408dc91efaf2b0`. The captures use the synthetic fleet on an API 36 Google APIs KVM emulator in airplane mode.

## Phone

The Pixel 8 profile ran at 1080 × 2400 px, 420 dpi and font scale 1.0. The [phone receipt](phone/receipt.json) records the requested scenes, matched Android accessibility bounds and captured taps.

- Both themes show the fleet list, draft selectors, the approval and six-line expansion, notices, the two wake states, the unseen list indicator and the transcript activity disclosure.
- Both themes show the resting timeline, the held preview and the accessible picker. The dark frame after the agent pill tap shows the Related agents sheet. The corresponding light frame shows the pill after the tap, with the sheet still closed.
- Both Settings scene intents initially opened the Settings landing page on the phone. Provider and Targets screens require taps inside the Android app.
- The guest's transition and animator scales were set to zero late in the light pass, after its first Related agents tap. The dark pass uses zero scales.
- Compact thread titles can ellipsize. In scene 19 the Jump to bottom control overlaps part of the approval area while both notices are visible. The expanded approval continues below the visible transcript on the phone.

## Tablet

The Pixel Tablet profile ran at 2560 × 1600 px in landscape, 320 dpi and font scale 1.0. Guest animation scales were zero. The [tablet receipt](tablet/receipt.json) includes the display metrics and Android accessibility bounds.

- The fleet and transcript share the screen. Both themes show the expanded transcript command, six-line approval, notices, unseen list, draft and scheduled wake above Running commands.
- Both themes show the Related agents sheet and the timeline picker after targeted taps. Tapping the wake delivery divider gives the pinned wake card a visible focus outline.
- The tablet starts directly in the Targets and Providers screen for the two Settings fixtures. The extra navigation label checks did not find a unique match. The captures show the Providers page with its Target field closed.
- The Thread menu action measured 88 × 88 px on the tablet, corresponding to 44 × 44 dp. The matched phone action measured 116 × 116 px at 420 dpi.
