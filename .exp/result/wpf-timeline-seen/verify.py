"""Validate timeline state and destination assertions from the archived fixture runs."""

import json
from pathlib import Path

ROOT = Path(__file__).resolve().parent


def read(name):
    return json.loads((ROOT / name).read_text())


def events(directory, theme, scene):
    trace = read(f"{directory}/{theme}--{scene}.probe.json")
    assert trace["passed"]
    return trace["events"]


def label(event):
    jump = event["elements"]["transcript.jump"]
    return jump["name"] if jump else None


def destination_ids(anchors):
    prefix = "menu.item.timeline.prompt."
    return [key.removeprefix(prefix) for key in anchors if key.startswith(prefix)]


for theme in ("dark", "light"):
    rail = events("rail-probe", theme, "100")
    assert label(rail[0]) == "Jump to bottom"
    assert any(event["focusedId"] == "menu.item.timeline.prompt.pl0-u" for event in rail)
    assert rail[-1]["focusedId"] == "timeline"
    assert rail[-1]["elements"]["transcript.row.pl31-u"]

    jump = events("jump-probe", theme, "100")
    assert label(jump[0]) == "Jump to bottom"
    assert label(jump[-1]) is None
    assert jump[-1]["elements"]["transcript.row.pl31-u"]

    incoming = events("incoming-probe", theme, "100@incoming-proof")
    assert [label(event) for event in incoming[:3]] == [
        "Jump to bottom", "1 new message", "2 new messages"
    ]
    assert all(event["elements"]["transcript.row.pl17-u"] for event in incoming)
    assert all(label(event) == "2 new messages" for event in incoming[2:])

    for variant in ("base-captures", "candidate-captures"):
        scene = read(f"{variant}/{theme}--100.anchors.json")["anchors"]
        assert scene["transcript.row.pl17-u"]["visual"][1] == 88
    for variant in ("base-captures", "candidate-captures", "composer-captures"):
        scene = read(f"{variant}/{theme}--100@group@e-pane.anchors.json")["anchors"]
        assert destination_ids(scene) == [f"pl{i}-u" for i in range(7, 11)]
    approved = read(f"100@group@e-pane-timeline-{theme}.anchors.json")["anchors"]
    assert destination_ids(approved) == [f"pl{i}-u" for i in range(5, 9)]
    print(f"{theme}: bottom label, incoming counts, focus, bottom jump and split destinations verified")
