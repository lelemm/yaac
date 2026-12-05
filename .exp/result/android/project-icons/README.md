# Android project icon fixture captures

Fixture source `81deffdb718b33ca84423c6173310b5c3ddb3bfc`, x86_64 debug APK SHA-256 `7186e67437be8efb27e1b37be287af3b338acb323177f4468608fed1a2e85266`. The debug `project-icons` scenario seeds bundled synthetic art in the ordinary offline Fleet demo.

The phone screenshots show artwork for local/api and devbox/yaac in their thread headers, a drawn icon alongside fallback monograms in the grouped list, and artwork alternating with monograms in Settings Projects. Settings shows Change icon for seeded art and Icon for projects without art. Navigation was limited to the seeded list, two synthetic threads, and Settings Projects. No icon editing or approval actions were taken. Both local and devbox registrations fit in the same phone viewport.

The native APK build passed with the Android Gradle unit suite. All 228 tests across 41 suites passed, including ProjectIconTest. The final fixture-only Rust rebuild kept the unchanged unit tests up to date. The earlier fixture-only startup error was fixed before these captures.

- [Phone receipt](phone/receipt.json)
- [Unit test counts](tests.json)

The landscape tablet shows list and thread header simultaneously, including the synthetic artwork and monograms. Settings Projects shows both types beside the project title and the corresponding icon action. Both local and devbox projects fit on screen. The staging target remains the existing synthetic offline target.

- [Tablet receipt](tablet/receipt.json)

The completed matrix contains 20 visually checked PNGs across both profiles/themes, with zero scene failures.
