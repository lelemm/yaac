# Docked terminal capture

VM job `69ba470d` used renderer source `61c28fab34bc42677764f0400504e2086f3462c0`.
The two `term-panel-open` captures show the final shell prompt after the grid
reports its arranged size. Both diagnostic and strict anchor counts are zero.
The `chat-surface` region is 182 DIP shorter in WPF because its capture exports
the conversation grid. The egui region extends through the terminal. The
composer is 5 DIP higher in WPF. Whole-frame pixel differences are 22.98% dark
and 23.60% light. Visual review and native keyboard parity remain open.
