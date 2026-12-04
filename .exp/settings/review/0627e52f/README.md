# SSH Settings review fix

Candidate `0627e52f727f6196b08a6e2eea5f410010bd0baf` over exact `78903c21d024f65c0e198d5b73f0805f668aab88`.

The test scenarios use the fleet demo and its scripted SSH backend on the isolated capture account.
The opener test opens the empty SSH form with Space, tabs to a form field, and cancels with Escape.
The pre-opened scene starts at Key file, tabs to Browse and Passphrase, returns to Browse,
then cancels and checks the surviving Set up action of the legacy row.
The blank-key test uses Space on the Connect button with an empty field and checks that the
sign-in form remains open. A shared app regression test records zero backend calls for that case.

Both themes are included for each native case. The VM guard checks foreground HWND and PID
before sending each key. No actual server connection, file selection, or key installation
is attempted. The 360×480 fixture is offscreen only under the native VM size policy.

`native-focus.tsv` summarizes the four passing candidate keyboard runs and the two
reproduced baseline failures. The Windows blank-key proof and candidate painted retake
are queued. The same-host egui frames, including compact Targets, have identical RGB,
anchors and regions. `egui-tests.log` records all 15 passing Settings/Targets tests.

The controller executable and renderer DLL checksums are in `binaries.sha256`.
See the capture runbook and the archived plans under `reproduction/` to reproduce on Arch.
