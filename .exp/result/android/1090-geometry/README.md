# Android 1090 geometry captures

The exact fixture source is `945a46c8057f214da86b21e46d3c96a5a54891da` (product `627579f8`). The x86_64 debug APK SHA-256 is `f14a2de216479260678f380cbd42eb7540df3b41b3466f54a4eb7a654078c756`. Both profiles use API 36, a disposable emulator, and the offline fleet fixture.

The phone capture shows aligned titles and ages, separate activity and provider marks, packed groups, Settings and its full update section, and the bottom of Settings. The last synthetic update text bounds are [53, 1646, 1027, 1744] in both themes, leaving 656 px to the bottom of the 2400 px framebuffer; further Settings controls are visible below that text. The fixed outlined Jump pill is visible in the ordinary fixture at the composer edge, including alongside the orchestrator rail. Both Fix frame decoder jump-approval captures show the three complete approval actions. No decision or update action was pressed.

- [Phone receipt](phone/receipt.json)

The tablet capture shows the same list and update states in split layout, including the Settings navigation bottom. The last synthetic update text bounds are [40, 650, 400, 763] in both themes (837 px clearance to the framebuffer bottom). The remaining Settings controls below it are visible. The tablet starts with the orchestrator selected. Its first pass stopped the ambiguous title tap, and the retake verified the selected transcript title directly before the scroll. The Jump pill and rail appear together. Both approval frames expose every choice after the Jump action.

- [Tablet receipt](tablet/receipt.json)

The completed matrix contains 40 screenshots, 20 per profile, with both themes and zero scene failures in the published runs.
