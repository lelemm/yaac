# Android revamp captures

The x86_64 debug APK was built at `dc026dd73a0e5d92ab03c3a7ee8081ddb9b6ea65`. Its SHA-256 is `5a2e89f84edc6133e15c9e4660a447a3bf57eba6db3b75a2f4408dc91efaf2b0`. The captures use the synthetic fleet on an API 36 Google APIs KVM emulator in airplane mode.

## Phone

The Pixel 8 profile ran at 1080 × 2400 px, 420 dpi and font scale 1.0. The [phone receipt](phone/receipt.json) records the requested scenes, matched Android accessibility bounds and captured taps.

- Both themes show the fleet list, draft selectors, the approval and six-line expansion, notices, the two wake states, the unseen list indicator and the transcript activity disclosure.
- Both themes show the resting timeline, the held preview and the accessible picker. The dark frame after the agent pill tap shows the Related agents sheet. The corresponding light frame shows the pill after the tap, with the sheet still closed.
- Both Settings scene intents initially opened the Settings landing page on the phone. Provider and Targets screens require taps inside the Android app.
- The guest's transition and animator scales were set to zero late in the light pass, after its first Related agents tap. The dark pass uses zero scales.
- Compact thread titles can ellipsize. In scene 19 the Jump to bottom control overlaps part of the approval area while both notices are visible. The expanded approval continues below the visible transcript on the phone.
