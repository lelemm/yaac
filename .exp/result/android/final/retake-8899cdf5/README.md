# Android UI retakes

These frames use Android capture source `8899cdf5745383e693ba6051fce08824e9f34fcb`.
The x86_64 APK SHA-256 is `0f0fc6ffcd27570f9ca625ea3909305b3567d63c0bc4cbb88be694014fc4c57d`.

## Phone

- Both themes show the wrapped orchestrator title with its status beneath it and the Related agents sheet after a verified tap. The wake card stays above Running commands. The command line has no leading play mark.
- The approval fixture shows the collapsed and expanded command. Scene `19` places the Jump to bottom control outside the transcript. Allow once remains below the resting transcript viewport in that scene, and the two scroll gestures in this pass did not reveal it.
- The Settings taps open Targets and the Providers Target selector in both themes. The thread menu opens and Expand all tool lines reveals activity details in scene `85`.
- The list and thread headers have no Commander button. The phone's initial ADB Ctrl+Space injection used the command's default input source and left the catalogue closed. The tablet probe uses an explicit keyboard source.
- The receipt records the matched node and clickable ancestor separately. For example, the Thread menu and the Expand all tool lines row have 126 px clickable heights at 420 dpi, corresponding to 48 dp.

## Tablet

- The resting fleet and billing-service thread have no Commander button. Ctrl+Space from the verified billing-service fixture opens the catalogue in both themes when ADB uses its keyboard input source.
- Both themes show the wake above Running commands, the approval expansion, the open Related agents sheet and the checked Providers Target option.
- Scene `19` shows the notices and separate Jump to bottom control at rest. One transcript swipe reveals Allow once in each theme, with the jump control still below the transcript.

## Phone action follow-up

The same APK was launched again in a fresh phone profile. In both themes, tapping Jump to bottom reveals Allow once in scene `19` without a swipe. Ctrl+Space with the explicit keyboard input source opens the Commander catalogue from billing-service. The [phone action receipt](phone-actions/receipt.json) records both observed outcomes.
