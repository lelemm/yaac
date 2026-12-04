# Stage 3 · Remaining Settings pages · Reviewer 2

**Hold at `bfd66f4`.** Twelve egui pages, 68 requested scenes in each theme, including the 960×600 minimum. The clearest reasons to hold are the missing update controls on About, bare Enter restarting the app from Advanced, and a five-line Skills editor whose real text control grew to 560 units high.

| Rubric row | /10 | Evidence |
| --- | ---: | --- |
| Geometry and hierarchy | 8 | The title starts at x244 at both window sizes. Providers’ children start 16 units inside their parent. The font controls overlap, and the multiline widget can outgrow the field the user sees. |
| Typography and scanning | 9 | Keyboard keeps Shortcut and In terminal identifiable through the wide and stacked layouts. Providers gives each instance an identifying caption available on keyboard focus. About aligns selectable build values within their section. |
| Interaction and discovery | 8 | The voice-language menu opens inside the window, and key capture and conflict cancellation are keyboard-operable. Local hub retirement lacks modal focus handling. An offline instance still offers a live Refresh. |
| Theming and surfaces | 8.5 | Across 2,666 scoped anchors in one theme, the only theme differences were six current-theme value text rectangles. Failure branches still paint entire messages in warning or failure ink and omit the status glyph. |
| Visual economy | 9 | Notifications, Terminal, Android and Approvals use the same quiet right-hand control slot. Keyboard adds two labelled columns where they carry distinct information. Imported themes put four swatches on a single row and the font preview stays beside the chooser. |
| Operational continuity | 7.5 | The tests catch real losses of dispatch. About still drops existing update entry points, Advanced accepts Enter on Restart, and Skills cannot enter a multiline description available in WPF. |

## Blocking defects, in priority order

1. **About 68 and Advanced, both themes, update offered/ready/failed.** About’s `settings.section.components` ends after the version facts and Refresh. There is no window Download, progress, Retry or Restart and no remote-PC update offer. The existing WPF About implements both paths (`wpf/settings.rs:1440–1479`). Advanced alone calls the two painters. Its `settings.row.windowUpdate.action.activate` also passes `explicit=false` for Install, so Enter on Restart reaches `app.install_update()`. Restore the contextual offers on About, including the failure/retry state, and share the explicit Restart activation rule. Exercise both pages with a mock installer. Enter must produce zero restarts and Space or a pointer click exactly one. Keep the remote PC’s identity through confirmation.
2. **Skills editor, About report and other users of the multiline field, both themes.** At 960×600 I gave the existing Skills widget 27 short newline-terminated lines in a debugger. The painted `settings.flow.skillEditor.field.markdown` ran y558–682. Its actual text-edit response ran y570–1130. The exported field hit is the hand-allocated plate, so an anchor-only check misses this. `desired_rows` establishes a minimum. Give the inner editor a clipped, scrollable viewport with visible caret tracking, keep the page controls reachable, and use 12 units of vertical inset. In `68@report` the eight-line plate is 176 high instead of 184. In `settings-skills@editor`, `settings.flow.skillEditor.field.description` is single-line (32 high), although the inventory records a WPF textarea. Support typing, saving and reopening a description with a line break. Test long wrapped content and End/Tab in the real minimum window.
3. **Hubs, both themes, This PC → Remove.** The local row opener is `settings.row.hub.local.action.remove` at [968,178,76,32]. It reveals `settings.flow.retireHub`, an inline plate with an ordinary primary Remove. The other hub rows remain in the same interaction scope. The code manually consumes Enter, but has no modal Tab cycle or Cancel-on-open focus. The supplied `@remove` screenshot is for forgetting a saved remote hub, a different operation. Use the B confirmation form for local retirement, retain the destination selector and blocked reason, and restore focus on cancellation. Revalidate the selected destination by stable hub identity before retirement. The current view stores an index and the handler can detach and continue if selecting that index fails.
4. **Providers `17@offline`, both themes.** The Connection Refresh explains that staging is offline. The instance Refresh at `settings.row.provider.staging.codex.action.refresh` [798,276,73,32] remains live and sends the same routed probe to staging with the instance ID. The enabled switch and outside-tools/trust edits likewise have no offline gate in the instance painter. Apply one availability rule to operations that need a live target, keep the reason reachable on focus, and retain reading/disclosure of cached facts. Verify zero requests offline and an exact target/instance after reconnecting.
5. **Appearance default and `@min`, both themes.** At 960×600 the Normal font Import hit spans x736.28–848.28 and the selector hit x844.28–944, both at y452–484. Code font repeats the four-unit overlap at y556. Allocate Import relative to the selector’s outer hit edge, including its eight-unit outdent. Assert disjoint hits and click both adjacent edges. Centre clicks cannot detect this.
6. **About component/diagnosis errors and Advanced failed WSL update, both themes.** Under `settings.row.component.*.value`, an outdated component is passed as a failure and its whole explanation is painted in failure ink. `settings/hubs.rs:574` also renders diagnosis and remote-PC errors as caption text without a glyph. The WSL retry branch at `settings.rs:419` uses a tinted paragraph, a six-unit gap and a filled Retry. Use the agreed 16-unit semantic glyph, neutral UI 14/20 explanation, and quiet Retry. Capture one actual error in each theme and preserve selectable error details.

## Polish

- **Notifications `@off`, both themes.** `settings.row.includeQuestions.toggle` and the other dependent controls correctly remain editable. Their reason is exposed to accessibility and on pointer hover. Use the existing focus-tip behavior so a sighted keyboard user can also tell when the saved preference takes effect.

## Operation and test evidence

I checked the 126-entry inventory across Providers (32), Skills (13), Approvals (2), Appearance (13), Window (4), Android (1), Keyboard (9), Terminal (3), Notifications (4), Hubs (31), Advanced (8) and About (6). The counts include separate entries for fields, cancellations and confirmations. The missing entry surfaces and lost editing behavior are listed above. Several operations still exist elsewhere, including window updates from Advanced. Reachability on the named page matters.

- **Preferences and Appearance.** The focused suite covers all three Terminal flags, the Android switch, dependent Notifications edits, both Approvals slots, renderer retry, voice selection, theme application and font selection. At 960×600 the voice-language menu shares the trigger’s right edge (x944), starts at y48 and ends at y592. English names are displayed while native-name type-ahead remains available. The font overlap is the exception to the observed minimum-window geometry. Native chooser completion was not independently exercised.
- **Keyboard, Skills and Providers.** The suite covers opening-key release, clear/reset, conflict cancellation/replacement, skill open/save/removal, and the exact target and instance for enable/remove. Provider configurations, capability gates and model identities come from runtime descriptors. I found no hardcoded model IDs in the painter. The focused provider test exercises the page Refresh, not the per-instance Refresh. Home default/confirmation and guidance editing still lack equivalent evidence from the visible controls in that suite.
- **Hubs, Advanced and About.** Saved-hub removal and initial transfer have effect assertions. The four assigned confirmation routes have B descriptors. Local retirement is a separate existing destructive flow. The 19 focused tests do not establish all offer states, route approval, stale retirement destinations or all four confirmation effects through the visible controls. In particular the About test checks Refresh and the exact clipboard report, so it passes with the update buttons absent. For the fixes above, drive the conditional controls at 960×600 and check the target, call count and result from a state where the effect has not yet occurred.
- **Three independent mutations.** All 19 focused Settings preference tests passed normally. I then forced three handlers to return early in separate debugger processes, leaving source and binary untouched. Suppressing Clear cache yielded zero clear requests where one was required. Suppressing Add hub left its form open and failed the test, which also checks the persisted address and label on the normal path. Suppressing About Refresh yielded zero component requests where one was required. All three mutations were detected.

**Revision boundary.** Scores apply to `bfd66f4` and the 68 scene pairs from the request. I used that revision for source citations after the worktree advanced. Clear cache was direct and explicit in the assigned candidate and brief. The later owner ruling in §C and implementation in `b0bcce7` add a confirmation and need to be judged together on the next candidate. Cross-renderer identity is deferred. I have no further change to propose to the agreed page grammar.

## Round 2

**Hold at `a018e8c`.** Five of the six fixes pass. About’s remote-PC update button is back, but it is disabled after the handshake that establishes the PC actually needs the update. The other outstanding issue is a false-positive effect assertion for provider-kind selection.

| Rubric row | /10 | Evidence |
| --- | ---: | --- |
| Geometry and hierarchy | 9 | At 960×600 the font hits have an 8-unit gap. The 124-high Skills markdown field has its own scroll gutter. The eight-line About report now measures 184 units in both themes. |
| Typography and scanning | 9 | Keyboard retains its labelled columns and Providers its instance groups. The three-line Skills Description wraps at the available width and the long-content scene keeps Save visible. |
| Interaction and discovery | 8.5 | Local retirement opens on Cancel, rejects a vanished destination and restores its opener. The remote-PC button tells the user to reconnect even after the selected older hub has just answered. |
| Theming and surfaces | 9 | The WSL failure, interrupted download and diagnosis error use neutral text with a separate semantic glyph in both themes. The blocked retirement dialog keeps its reason visible beside the actions. |
| Visual economy | 9 | Advanced shows the WSL error once with a quiet Retry. About shows the contextual update action beneath Components. The Skills editor scrolls within its plate. |
| Operational continuity | 8 | Download, Retry and explicit Restart reach the update worker on both pages. The remote-PC mismatch route fails before confirmation, and skipping the provider-kind assignment leaves its cited test green. |

### Disposition of round 1

1. **Update entry points — fixed with a new blocking problem.** The window Download, Retry and Restart routes are fixed in About and Advanced. Enter, Ctrl+Enter and Shift+Enter leave Ready unchanged. Space sends one restart. In `68@pc-update`, both themes, `settings.row.hubPcUpdate.action.activate` is [804,733,240,32]. The test creates an attached client with a matching-build hello, then changes the stored build to make the PC appear older.
   
   I changed only the decoded hello reply in the running test, from hub build 1075 to 1074, before the real client compared it with window build 1075. The client took its normal `HubOutdated` branch and remained unattached. The first assertion that the button opened a confirmation failed at `preferences_review.rs:297`. The guard at `settings.rs:446` treats this as a lost connection. About, Advanced and the compatibility screen share that guard. The hub explicitly serves `UPDATE_REQUEST` after a version mismatch (`yaac-hub/src/core.rs:950`, `docs/install.md`, “Updating from the phone”).
   
   **Fix:** allow the identified, live, older hub to receive this explicit recovery request. Preserve the blocked states for a lost connection and a changed identity. Retain the identity supplied by hello for the mismatch case, including local/bridge routes without a remote address. Drive a lower-build hello through the client, open the confirmation on Cancel, verify Cancel and Enter send zero requests, and check that Space sends the expected build exactly once to that route.
2. **Fields — fixed.** In `settings-skills@long`, both themes, Description is 84 high and the markdown field is 124 high with a 100-high inner scroll gutter. The focused minimum-window test pastes 27 wrapped lines, edits at End, and checks the saved bytes and bounded interaction rectangle. I agree with the one-logical-line ruling. The hub already enforced it. A 242-byte value prevents Save, pasted line breaks become spaces, and Enter advances without saving. The saved description matches the normalized text.
3. **Local retirement — fixed.** `settings-hubs@retire` and `@retire-blocked` show a B dialog with Cancel focused. The test changes the destination from one saved hub to another through the selector, removes that destination, and observes zero retirements. Esc restores the opener. In the explicit no-destination case Space retires once.
4. **Offline provider actions — fixed.** `17@offline` keeps cached guidance readable. The instance actions inherit the offline reason and expose it on keyboard focus. With the target offline, activating its Refresh and enabled switch records zero requests. After reconnecting, the test receives both requests with the expected target and instance.
5. **Font hits — fixed.** In Appearance `@min`, both themes, Import ends at x836.28 and the selector starts at x844.28 for both font roles. The focused suite exercises the adjacent edges. The page-wide disjointness check covers exported, visible Settings hits in the initial view of each page.
6. **Status rows — fixed.** `68@diagnosis-error`, `68@retry` and Advanced `@wsl-error` show the standard glyph and neutral explanation. WSL Retry is a quiet 59×32 action. Component warnings use the shared warning row. The round-1 Notifications polish is fixed as well. Inert controls now expose their explanation on keyboard focus.
   
The owner’s Clear cache confirmation is present. Its focused test verifies cancellation, focus return, and a single explicit clear. I accept the revised danger-colour ruling.

### Continuity audit and mutations

All 126 inventory IDs appear exactly once. The published classification totals 112 direct effects, seven request assertions and seven shared paths. **One sampled direct-effect classification is unsupported.** In `17@add`, both themes, the relevant control is `settings.row.providerKind.choice`. The fixture contains two provider kinds. The painter selects the first when the form opens, then the test presses Home and derives its expected kind from the form. The payload can match with the selector assignment removed.

| Audit entry | Early return in the running binary | Observed result |
| --- | --- | --- |
| `settings.providers.add.kind` | Return from the form callback before assigning the chosen kind, `providers.rs:917` | **Survived.** The cited add/edit test passed with the original kind. Select a different runtime kind and assert its independently captured ID in the add request. Keep a case that explicitly exercises the home-capable kind. |
| `settings.updates.pc.confirm` | Return before dispatching `Action::UpdatePc`, `settings.rs:476` | **Detected.** The attached-fixture test observed zero requests and expected one. It establishes dispatch once the dialog is open. |
| `settings.hubs.local.remove.confirm` | Return at entry to `remove_local_confirm`, `app/local_choice.rs:314` | **Detected.** The fake retirement worker received zero calls and the test expected one. |

Two shared-path reasons hold. **Fixed previous/next terminal routing** uses the same toggle handler keyed by the command. The core test checks a fixed chord with an independent routing override, and the terminal reads both commands’ flags separately. **WSL Retry** uses the same `Action::RetryHub` exercised by the scripted WSL failure test, which observes zero automatic retries and the expected worker calls after explicit activation. These are valid shared-path claims. Neither claims a dedicated press through its exact Settings row.

I independently ran the 20 preference tests and 23 review tests serially. All 43 passed on the unmodified handlers. The three early returns and the mismatched-hello probe were process-local debugger changes. I reviewed the requested revision and excluded the concurrent danger-colour work from scoring. **To pass:** restore the live build-mismatch recovery path and make the non-default provider-kind assignment necessary for its cited test to pass.

## Round 3

**Pass at `036cc64` for the twelve remaining egui Settings pages.** Both round-2 findings are fixed. I found no new defect in the changed surfaces.

| Rubric row | /10 | Evidence |
| --- | ---: | --- |
| Geometry and hierarchy | 9 | The live update action in `68@pc-update` occupies [804,551,240,32] in both themes. The minimum-window hit-area check passes across Settings, including the separated font controls. |
| Typography and scanning | 9 | About identifies the window as build 1075, the hub as 1074 and the update destination as Lab. Its component warning and action agree on which machine needs updating. |
| Interaction and discovery | 9 | A reachable older hub opens confirmation on Cancel. A disconnect or an unexpected hub identity prevents activation and gives a specific reason. Reconnecting to the expected hub restores the action. |
| Theming and surfaces | 9 | In both themes Clear cache and Transfer use the regular primary, while Remove skill and local retirement use the danger fill. The shared action table checks appearance and explicit activation independently. |
| Visual economy | 9 | About places one update action beneath Components. The status glyph carries the warning colour and the button names the destination and build without repeating the explanation. |
| Operational continuity | 9 | The identified older hub receives exactly one explicit update request. The same-build WSL servicing path also passes, and the revised provider-kind test verifies a change away from the initial value. |

**Remote-PC recovery — fixed.** I reran the 960×600 About flow with a 1062 hello and a 1081 client, changing the fixture inputs in debugger memory before client creation. The normal decoder retained the hub identity. Cancel, connection loss, a hello from the wrong hub and bare Enter all yielded zero update requests. After the expected hub reconnected, Space sent exactly one `hub/update/request` for build 1081. At dispatch I observed the expected identity `lab-hub` and `attached=false`, the state that previously blocked recovery. The five focused WSL tests also passed, including the admitted same-build hub servicing both binaries.

**Effect assertions — fixed.** Add instance starts with Claude selected, selects Codex from the menu and checks the submitted target, kind, socket and home against predetermined values. I suppressed three different actions on the final binary. Each cited test failed on the affected value or request count.

| Suppressed action | Observed failure |
| --- | --- |
| Set the Approvals fallback model | Main retained its expected value. Fallback stayed empty where the test expected `approval-fallback-fixture`. |
| Change the Advanced diagnostic target | The selected target remained `local` where the test expected `wsl-ubuntu`. |
| Send the confirmed provider-home change | The two earlier requests were present. The third request carrying the confirmed change was missing. |

I ran the 73 Settings tests, five WSL hub tests, four core host-update tests and the shared dialog-action policy test on the final pin. All passed with the original handlers. The fault injections were process-local. This pass covers egui; cross-renderer identity has its own review.
