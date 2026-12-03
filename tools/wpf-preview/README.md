# YAAC Windows WPF renderer

Choose **Windows WPF** under **Settings → Window → Renderer** and restart YAAC.
To choose WPF for a single start, run `yaac.exe --renderer windows-wpf`. The Windows
installer includes its self-contained .NET runtime. The WPF window uses the same Rust
controller and hub connection as the standard window. The renderer and controller exchange
messages over anonymous pipes.

Windows tray behavior follows **Keep running in the tray when closed**. The tray icon opens
YAAC, shows when a thread needs attention, and offers **Quit** in its menu.

To test with demo data on Windows:

```powershell
.\yaac.exe --demo fleet --renderer windows-wpf --theme dark
.\yaac.exe --demo fresh --renderer windows-wpf --theme dark
```

**Demo: play the story** includes the standard fleet scenarios and **Mark finished agents unread**.
Use the latter to try **Mark all as read** in the related-agents card or dock.
**Stream a reply in this thread** runs the existing scripted demo turn. Choose an idle thread for the test.

In a demo thread, use the composer to exercise Markdown styling, drop an image to see the
attachment thumbnail, and open a finished turn to reveal its tool activity and file changes.

## Build

From the repository root in Windows PowerShell with Rust and the .NET 10 SDK:

```powershell
cargo build --locked --release -p yaac-app --bin yaac
dotnet publish tools/wpf-preview/Yaac.WpfPreview.csproj -c Release -r win-x64 --self-contained -o dist/wpf-preview/wpf
Copy-Item target/release/yaac.exe dist/wpf-preview/yaac.exe
```

Keep the entire output folder together. To test a native local provider, use an installer build
or include the Windows YAAC daemon and its Node runtime as described in the install guide.

Settings actions with a controller-provided confirmation open a card inside the window.
Cancel, Esc and a change to the proposed hub or destination dismiss the card. Only the
explicit confirmation dispatches the action. The controller checks the offered operation
and its target again before applying it. Bare Enter cannot confirm Delete.

## Capture a desktop review scene

Pass an ID from the Rust screenshot table to both the demo controller and the preview.
With a matching Windows controller next to the preview, for example:

```powershell
.\Yaac.WpfPreview.exe --controller .\yaac.exe --demo fleet --scene 102 --theme dark --capture-ui C:\Temp\102-dark.png
```

Use `light` for the paired capture. Scene 08 opens the model selector, 28 and 131 open the
related-agents card. Scenes 02h and 132h show hovered and focused rows in the live templates.
Use `--capture-menu effort`, `mode` or `agents` to open an available composer selector.
In a draft, `--capture-menu project` opens the project selector in the header caption. In pipe mode the launching process supplies the
same scene to `yaac --wpf-controller <id> <theme>`. Capture mode realizes the window for text,
virtualized lists, popups and asynchronous file/terminal frames. Application dialogs are rendered on the scrim inside the main window. Native popup placement
is constrained by the actual monitor.
The older `--capture-ui` invocation without a scene retains its offscreen path.

The capture-only scenes in `design::sheet::PAGES`
use the prefix `ux-states-`. They
read their cell rectangles, copy and forced interaction states from the controller.
Each scene PNG has a sibling `.anchors.json` with measured element bounds in logical units.
Capture mode enables WPF software rendering even in a disconnected Windows session and checks the output for visible content.
Capture each scene with both `--theme dark` and `--theme light`.

The WPF process reads its initial metrics and built-in palettes from `Assets/design.json`.
The first live design frame replaces these resources. To regenerate the embedded snapshot
from a freshly built controller, run this at the repository root with its executable on PATH.

```python
import json
import pathlib
import subprocess

with subprocess.Popen(["yaac", "--wpf-controller", "fleet", "dark"],
                      stdin=subprocess.PIPE, stdout=subprocess.PIPE) as controller:
    try:
        design = json.loads(controller.stdout.readline())["views"]["shell"]["design"]
        output = pathlib.Path("tools/wpf-preview/Assets/design.json")
        output.write_text(json.dumps(design, indent=2, sort_keys=True) + "\n", encoding="utf-8")
    finally:
        controller.terminate()
```

The Rust test `wpf_bootstrap_matches_controller_design` checks the snapshot against the live frame.
