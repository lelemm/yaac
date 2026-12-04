# Composer editor fill and focus

Source `05acd23a877fafaabac2e73357237fe359be48b4` was published with the exact `d9ec53981e0d416988030fd7bd62be57b829d99c` controller after the reuse guard passed. The two WPF packages differ only in renderer source for this follow-up. The composer hint and inert action proof is recorded separately at `607c51b420127dc019fc52114fd8859b7ee044d8`. This change reuses the existing transparent `PART_ContentHost` TextBox template and uses `YaacFocus` for the plate stroke when the editor has keyboard focus. The existing shell tint and outline continue to use `YaacShell`. [Build](windows-build.log) · [Runtime hashes](runtime.tsv).

The owner’s custom theme screenshots showed plate RGB `#3C3836` in both renderers. WPF's focused inner fill was `#272625` and its stroke was `#FF9D4C`, against egui's uniform `#3C3836` and `#EBDBB2` stroke. The native test fixture below uses the stock dark and light palettes. The same WPF palette projection maps `YaacInput` and `YaacFocus` to egui's fill and focus roles for custom themes.

## Geometry and editor controls

The before and after composer editor visual and hit rectangles match in all 12 paired offscreen frames. The hosted viewport matches the whole editor when there is no visible scrollbar. The stock 720 chat measures 520×66 DIP and the wrapped 720 and split 960 each measure 296×66 DIP. Actual visual hit tests at the left, center, and right resolve to the editor in each tested viewport. The long multiline control measures 620×157 DIP in the offscreen layout and shows its full text without a visible scrollbar. Both themes show zero changed editor RGB pixels in the unfocused offscreen crops. Shell tint and outline and the waiting-approval Queue state were also retained. [Viewport and paint measurements](viewport-and-unfocused.tsv) · [Offscreen anchors and hit checks](focus-candidate/) · [Long control before](focus-scroll-base/) · [Long control after](focus-scroll-candidate/).

The editor remains the same native TextBox with its multiline, IME, caret, selection, clipboard and file-picker handlers. The template change leaves those properties and handlers in place. The native paint capture exercised focus and caret rendering. It did not synthesize IME, paste, file picker or selection input.

There are no Rust, theme or fixture changes in this focus commit. The pinned egui references and ordinary composer controls from the prior evidence therefore remain applicable.

## Native focused and unfocused paint

The dedicated Windows client capture checked the renderer PID and HWND, keyboard focus, and client dimensions at each state. The editor had keyboard focus for the first image and the attachment button for the second. Each successful pair measured 720×600 pixels at a verified 720×600 DIP and 96 DPI.

| Variant and theme | Focused editor center / plate side | Focused top stroke | Top when picker has focus | Focused vs unfocused editor RGB changes |
| --- | --- | --- | --- | --- |
| Baseline dark | `#1E1F21` / `#1E2128` | `#E6E8EC` | `#E6E8EC` | 19,182 / 19,536 |
| Candidate dark | `#1E2128` / `#1E2128` | `#C9CED6` | `#1E2128` | 18 / 19,536 |
| Candidate light | `#F3F4F7` / `#F3F4F7` | `#3A4050` | `#F3F4F7` | 18 / 19,536 |

The 18 changed pixels in each candidate interior form the visible one-pixel-wide caret. The baseline dark stroke remained when the picker held focus. The candidate stroke appears only with editor focus and uses the shared focus color in both themes. The baseline light runs stopped before capture because Explorer retained foreground. The initial candidate dark runs also stopped at that guard. After the channel owner deployed an exact-renderer UI Automation activation fallback, the one missing candidate dark pair passed.

- Baseline dark. [Focused](dark--narrow-720x600-composer-proof.base.focused.png) · [Picker focused](dark--narrow-720x600-composer-proof.base.unfocused.png) · [Client images and trace](focus-native-base/)
- Candidate dark. [Focused](dark--narrow-720x600-composer-proof.candidate.focused.png) · [Picker focused](dark--narrow-720x600-composer-proof.candidate.unfocused.png) · [Client images and trace](focus-native-candidate-dark-recovered/)
- Candidate light. [Focused](light--narrow-720x600-composer-proof.candidate.focused.png) · [Picker focused](light--narrow-720x600-composer-proof.candidate.unfocused.png) · [Client images and trace](focus-native-candidate/)
- [Exact RGB samples](native-paint.tsv) · [Baseline light activation retry](focus-native-base-light/) · [Candidate dark activation retry](focus-native-candidate-dark/)
