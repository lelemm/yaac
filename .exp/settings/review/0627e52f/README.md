# SSH Settings review fix

Candidate `0627e52f727f6196b08a6e2eea5f410010bd0baf` over exact `78903c21d024f65c0e198d5b73f0805f668aab88`.

The test scenarios use the fleet demo and its scripted SSH backend on the isolated capture account.
The opener test opens the empty SSH form with Space, tabs to a form field, and cancels with Escape.
The pre-opened scene starts at Key file, tabs to Browse and Passphrase, returns to Browse,
then cancels and checks the surviving Set up action of the legacy row.
The blank-key test uses Space on the Connect button with an empty field and checks that the
sign-in form remains open. The flow status has no AutomationId for this guarded VM worker
to read its literal UIA text. The shared app regression test separately verifies the exact
shared error constant, `Choose a key file.`, and records zero backend calls for that case.

Both themes are included for each native case. The VM guard checks foreground HWND and PID
before sending each key. No actual server connection, file selection, or key installation
is attempted. The 360×480 fixture is offscreen only under the native VM size policy.

`native.tsv` summarizes the exact focus transition at Escape, including the expected baseline
failure. `paint.tsv` records the visible change after Connect becomes available on the blank
Key file fixture. The side-by-side images compare pinned egui, exact base WPF, and fixed WPF.
`egui.tsv` compares same-host decoded RGB and the anchors and regions to pinned shipping egui
`210f355bb3342cb57857b21726229d8212385724` under software Vulkan. The same-host egui frames also
cover compact Targets at 360×480. `egui-tests.log` records all 15 Settings/Targets tests.

The controller executable and renderer DLL checksums are in `binaries.sha256`.
See the capture runbook and the archived plans under `reproduction/` to reproduce on Arch.

All six candidate native runs passed. The only RGB change in either WPF 22k frame is
inside the Connect control rectangle (3150 pixels per theme), with unchanged SSH anchors.
The WPF alpha channel for 22k is identical to the baseline. It ranges from 254 to 255.
The compact WPF frames also have the expected 360×480 dimensions and alpha 254–255.
Both scenes in both egui themes match RGB, anchors, and regions exactly.
