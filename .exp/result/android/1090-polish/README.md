# Android 1090 polish captures

The baseline is source `cfe1b8dfe357d7de0e29c3b3e8de1f51ac9ed187` with the synthetic 1090 fixture on top of `73d6121d`. The phone is 1080 × 2400 px and the landscape tablet is 2560 × 1600 px. Both run Android API 36 and use dark and light themes.

The baseline lists show the synthetic projects after tapping Later on the update overlay. Settings photos show the landing page, Targets, and the update summary after scrolling. The phone and tablet update screenshots show the full Example Workstation status. The Jump to bottom frames use the ordinary offline fleet and show Fix frame decoder away from the end of its transcript.

- [Phone receipt](before/phone/receipt.json)
- [Tablet receipt](before/tablet/receipt.json)

## Final candidate

The exact fixture source is `6935ca37c8f54d4859c5866d40ca79c28beb34b5` and the x86_64 debug APK SHA-256 is `36826e6ab0a6c73285c42e419edaab8fd09e29dad86baf0f8f9acf65bd241984`.

The phone capture covers 13 states per theme. It includes the packed list, Settings and Targets, the host update status and required-update page, the floating Jump to bottom pill, the complete approval actions after jumping, the orchestrator rail with and without the pill, the thread menu, the new side-tab picker and Related agents. Only the Jump action was pressed in the approval view. The required-update button was left untouched. Both normal demo side-tab pickers show fixture target availability.

- [Phone receipt](after/phone/receipt.json)

The landscape tablet capture covers eight states per theme. The split list and Settings navigation are visible alongside their content. The floating Jump pill overlays the approval control in the captured scrolled state. The next frame shows all three approval actions accessible after tapping the pill. The required-update action is untouched. The first tablet attempt stopped at the host workload threshold; a fresh disposable emulator completed the exact same APK on retry.

- [Tablet receipt](after/tablet/receipt.json)

The complete matrix is 24 baseline and 42 final candidate synthetic screenshots.
