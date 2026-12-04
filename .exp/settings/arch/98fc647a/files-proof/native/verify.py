import json
from pathlib import Path
import sys

receipt = Path(sys.argv[1])
git = "pane.files.row.src/app.rs.git"
traces = sorted(receipt.glob("*.probe.json"))
assert len(traces) == 2, traces
for trace in traces:
    result = json.loads(trace.read_text())
    assert result["passed"], trace
    events = result["events"]
    assert events[0]["focusedId"] == "pane.files.collapse.all", events[0]
    assert len(events) == 9 and all(event["foregroundHwnd"] == result["hwnd"] for event in events), trace
    cycle = list(zip(events, events[1:]))
    forward = [pair for pair in cycle if pair[0]["focusedName"] == "app.rs"
               and pair[1]["key"] == "Tab" and pair[1]["focusedId"] == git]
    reverse = [pair for pair in cycle if pair[0]["focusedId"] == git
               and pair[1]["key"] == "Shift+Tab" and pair[1]["focusedName"] == "app.rs"]
    assert forward and reverse, [(event["key"], event["focusedId"], event["focusedName"]) for event in events]
    print(trace.name, "actual file name and Git action exhibited both tab transitions on the guarded HWND")
