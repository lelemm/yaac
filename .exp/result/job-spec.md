# Inbox capture and keyboard job

Use the Arch Windows capture queue and an isolated profile per job. Keep the guest worker in the interactive YaacCapture console session, and keep one job active at a time. Use the standard submit/fetch route with documented fixture support from the queue owner. Record the package commit, actual controller source commit, console session, resolved scene, theme, process exit codes and errors in the receipt.

For each requested scene and theme, run the package's `yaac.exe --wpf-controller fleet <theme> <scene>` and `wpf/Yaac.WpfPreview.exe --pipe --demo fleet --theme <theme> --capture-ui <output>` with the existing bidirectional JSON-lines stdio connection. Keep stdout for the application protocol and stderr for logs. Archive PNG and .anchors.json sidecars. Reject a PNG missing the dialog anchors or containing only transparent pixels. Fixture list in both dark and light:

| Viewport | Scenes |
| --- | --- |
| 1280 × 800 | d-inbox-inputs, d-inbox-image, d-inbox-table, d-inbox-nested, d-inbox-many, d-inbox-many28, d-inbox-long |
| 960 × 600 | d-inbox-many@min, d-inbox-many28@min, d-inbox-long@min |

For keyboard checks launch a fresh visible renderer without `--capture-ui`. Confirm its HWND is foreground in the console before sending any key. Collect the returned `inbox.action` commands alongside the console output of the native probe. Compare captured keyboard results separately from built-in egui tests.

- **Inputs**. Environment opens on Enter. Escape closes the selector and restores button focus without changing its value. Dialog-level Escape respects the pending dialog. Reopen, verify Down reaches Production and Up returns to Staging, choose Staging with Enter. Verify Tab to Replicas and Shift+Tab back. Enter 7, increase the slider with Right from 10 to 15, Tab into the readout, enter 27 and confirm it snaps to 25. Space enables the release-channel flag. Deploy must send exactly `dialog:go` with `{"env":"staging","replicas":"7","canary":"25","notify":true}`.
- **Image**. Space selects the first radio, Tab advances to the second, and Space selects the second while clearing the first. Send must transmit exactly `dialog:send` with `{"verdict":"no"}`.
- **Nested**. Verify native copy from Repository, edit it, verify that Token is a password and Ctrl+C leaves the clipboard intact, select Later, reopen the same request and verify the edited draft. Restore the original clipboard contents after the probe.
- **Narrow actions**. At the minimum viewport, Tab and Shift+Tab through the many-action footer, then through a long wrapped action. Verify visible focus, scrolling into view and activation of the focused action.
- **Disabled and multiline**. The ten pinned scenes lack disabled-field and multiline editors. For complete native coverage, supply an additional inbox fixture with one multiline text field, one disabled selector with a saved value, one disabled checked toggle and one enabled toggle. Verify multiple lines survive Enter, clipboard editing and reopening. Verify disabled controls remain visually distinct, skipped by Tab and retain their values while an enabled control submits. Capture the same fixture with both renderers and themes if it becomes part of the parity target.
