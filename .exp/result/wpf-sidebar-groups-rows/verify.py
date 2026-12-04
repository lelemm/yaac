#!/usr/bin/env python3
"""Check the scope and state of the finished synthetic sidebar proof."""
import csv
import json
from pathlib import Path

root = Path(__file__).resolve().parent
evidence = root
group = "sidebar.group.g|p:devbox/portal-api|m:devbox"
fork = "sidebar.row.devbox/t-fork-1"
source = "sidebar.row.devbox/t-fix"
workers = "sidebar.row.local/t-orch.workers"


def document(folder, name):
    return json.loads((root / folder / name).read_text())


for folder, count in (("wpf-final-groups", 6), ("wpf-final-rows", 8), ("wpf-final-native", 2)):
    receipt = document(folder, "receipt.json")
    fixtures = receipt["fixtures"]
    assert len(fixtures) == count and all(item["passed"] for item in fixtures), receipt
    print(folder, receipt["job"], len(fixtures))


group_pose = ("discovery", "discovery@more", "discovery@focus")
theme_counts = []
for theme in ("dark", "light"):
    anchors = [document("wpf-final-groups", f"{theme}--{pose}.anchors.json")["anchors"] for pose in group_pose]
    eye = group + ".discovered"
    more = group + ".more"
    assert all(pose[eye]["visual"] == anchors[0][eye]["visual"] for pose in anchors)
    assert anchors[0][eye]["visual"][2:] == [50, 24]
    assert anchors[0][eye]["hit"][2:] == [50, 32]
    assert more not in anchors[0] and all(pose[more]["visual"][2:] == [24, 24] for pose in anchors[1:])
    older = anchors[0][group + ".older.fetch"]
    assert older["visual"][:2] == [36, 392] and older["visual"][3] == 32 and older["text"][0] == 44
    rows = document("wpf-final-rows", f"{theme}--12.anchors.json")["anchors"]
    assert fork + ".fork" in rows and source + ".fork" not in rows
    assert source + ".branch" in rows and source + ".harness" in rows and fork + ".harness" in rows
    assert workers in rows
    probe = document("wpf-final-native", f"{theme}--discovery.probe.json")
    events = probe["events"]
    assert probe["passed"] and len(events) == 22 and all(event["matched"] for event in events[1:])
    assert {event["foregroundHwnd"] for event in events} == {probe["hwnd"]}
    assert [events[index]["focusedName"] for index in (10, 11, 13, 14, 20, 21)] == [
        "Hide discovered sessions", "Show 10 discovered sessions", "Expand Portal API · 4",
        "Collapse Portal API", "Hide discovered sessions", "Show 10 discovered sessions"
    ]
    theme_counts.append(len(events)-1)
    print(theme, "eye", anchors[0][eye]["visual"], "more", anchors[1][more]["visual"],
          "older", older["visual"], "key steps", len(events)-1)


with (evidence / "frames.tsv").open() as table:
    frames = list(csv.DictReader(table, delimiter="\t"))
assert len(frames) == 16
assert all(row["egui_changed_anchors"] == "0" and row["egui_outside_sidebar_and_preview"] == "0" for row in frames)
assert all(row["egui_before_size"] == row["egui_after_size"] == "(1280, 800)" for row in frames)
print("egui", len(frames), "paired frames")
print("native", sum(theme_counts), "key steps")
