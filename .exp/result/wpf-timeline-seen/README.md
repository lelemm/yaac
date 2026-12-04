# Timeline initial and incoming message counts

Code `7aa0217eff48737eb17b93502fddcbedffb094c0` on combined base `b8d9aa9cbf919bf47f40b8a98872151b9e58bd9d`. The WPF render now initializes the selected transcript's seen count after counting the initial rows and before applying a scroll target. Later row updates on the same thread continue to count new messages while the view is pinned.

In both themes, scene `100` changes from **50 new messages** to **Jump to bottom**. The same `pl17-u` row stays at y=88. Native keyboard verification focused the rail, opened the first group, selected `pl0-u`, then used End and Enter to reach `pl31-u`. Focus returned to the rail after selecting the group entry and stayed there on the final jump.

- [Base captures](base-captures/receipt.json), [fixed captures](candidate-captures/receipt.json), and [native rail proof](rail-probe/receipt.json).
- [Packages and SHA-256 hashes](packages.sha256). The fixed package passed guarded controller reuse. Both it and the base used compatible controller source `fd42f03c8d3d650767f2d103e0c38a4d2e22c9c4`.

The incoming-count probe used a separate proof-only controller at `62c3c276469885f007b92a171a156c5f007c2f08` on branch `exp/wpf-timeline-seen-proof`. Its one named scene adds a draft to `100`. Native Send submits solely to the synthetic demo; the existing demo produces the user message and streamed reply. In each theme the Automation name went from **Jump to bottom** at Start to **1 new message** after Enter and **2 new messages** after the next key. The original `pl17-u` remained realized in every sample. The production patch includes only the C# count initialization. [Incoming-count traces](incoming-probe/receipt.json).

## Split chooser destinations

Both WPF variants and the upcoming composer source `05acd23a877fafaabac2e73357237fe359be48b4` offer `pl7-u` through `pl10-u` in the forced split group in both themes. Approved egui offers `pl5-u` through `pl8-u`. Both groups contain the forced marker `pl8-u`. The same shared function partitions the full prompt list into eight cells at the measured WPF viewport height and seven at the measured egui viewport height. That changes the prompts assigned together. Every prompt remains available through its own cell group and rail keyboard navigation. The upcoming composer package leaves the destination sets unchanged. [Composer split receipts and sidecars](composer-captures/receipt.json).

Activating **Jump to bottom** itself also passed in both themes. The native button opened at the historical pose, then Enter reached the latest row and hid the button. [Native button proof](jump-probe/receipt.json).
