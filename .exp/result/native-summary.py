import csv
import json
import sys
from pathlib import Path

output, *folders = map(Path, sys.argv[1:])
with output.open("w", newline="") as handle:
    writer = csv.writer(handle, delimiter="\t", lineterminator="\n")
    writer.writerow(("probe", "fixture", "session", "renderer_pid", "renderer_hwnd", "keys", "matched_keys", "all_hwnds_match", "passed", "page_title", "error"))
    for folder in folders:
        for path in sorted(folder.rglob("*.probe.json")):
            trace = json.loads(path.read_text())
            steps = [event for event in trace.get("events", ()) if event["key"] != "Start"]
            matched = sum(bool(step.get("matched")) for step in steps)
            same_window = bool(steps) and all(step["foregroundHwnd"] == trace["hwnd"] for step in steps)
            latest = trace.get("events", [None])[-1] if trace.get("events") else None
            title = (latest.get("elements", {}).get("settings.title") or {}).get("name", "") if latest else ""
            row = (folder.name, path.name.removesuffix(".probe.json"), trace.get("session"), trace.get("pid"),
                   trace.get("hwnd"), len(steps), matched, same_window, trace.get("passed"), title, trace.get("error"))
            writer.writerow(tuple("-" if value is None or value == "" else value for value in row))
