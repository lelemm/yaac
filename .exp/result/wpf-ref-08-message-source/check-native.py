import json
from pathlib import Path

root = Path(__file__).parent
source = "transcript.source.pl31-u"
expected = {
    "source-hover": ("14:53 · Sent from workstation", "14:53 · Sent from workstation (egui)"),
    "source-native-hover": ("14:53", "14:53 · Sent outside YAAC (Codex)"),
}
traces = sorted((root / "native-discovery").glob("*.probe.json"))
assert len(traces) == 4
for path in traces:
    record = json.loads(path.read_text(encoding="utf-8-sig"))
    assert record["passed"], record
    events = record["events"]
    collapsed, expanded = expected[path.stem.split("--")[1].split(".")[0]]
    assert [e["key"] for e in events[:4]] == ["Start", "Enter", "Space", "Enter"]
    assert [e["elements"][source]["itemStatus"] for e in events[:4]] == [collapsed, expanded, collapsed, expanded]
    assert all(e["focusedId"] == source for e in events[:4])
    assert all(e["foregroundHwnd"] == events[0]["foregroundHwnd"] for e in events)
    assert events[4]["focusedId"] == "sidebar.footer.status"
    assert events[4]["elements"][source]["itemStatus"] == expanded
    print(path.name, "toggle and focus departure passed")

traces = sorted((root / "native-unattributed").glob("*.probe.json"))
assert len(traces) == 2
for path in traces:
    record = json.loads(path.read_text(encoding="utf-8-sig"))
    assert record["passed"]
    for event in record["events"]:
        assert event["elements"]["transcript.row.pl31-u"] is not None
        assert event["elements"][source] is None
    print(path.name, "unattributed control passed")

traces = sorted((root / "native-recycle").glob("*.probe.json"))
assert len(traces) == 2
for path in traces:
    record = json.loads(path.read_text(encoding="utf-8-sig"))
    events = record["events"]
    assert record["passed"]
    assert [event["key"] for event in events] == ["Start", "Home", "Enter", "End", "Enter"]
    assert all(event["focusedId"] == "timeline" for event in events)
    assert [event["elements"][source] is not None for event in events] == [True, True, False, False, True]
    assert events[-1]["elements"][source] == events[0]["elements"][source]
    assert all(event["elements"]["transcript.source.pl30-u"] is None for event in events)
    print(path.name, "recycling passed")

traces = sorted((root / "native-tab-scoped").glob("*.probe.json"))
assert len(traces) == 4
for path in traces:
    record = json.loads(path.read_text(encoding="utf-8-sig"))
    events = record["events"]
    scene = path.stem.split("--")[1].split(".")[0]
    collapsed, expanded = expected[scene]
    assert record["passed"]
    assert [e["key"] for e in events] == ["Start", "Tab", "Tab", "Enter", "Space", "Enter", "Tab", "Shift+Tab", "Shift+Tab", "Shift+Tab"]
    assert [e["focusedId"] for e in events] == [
        "sidebar.footer.status", "", source, source, source, source,
        "timeline", source, "", "sidebar.footer.status",
    ]
    assert events[1]["focusedName"] == events[8]["focusedName"] == "Expand turn work"
    assert [events[i]["elements"][source]["itemStatus"] for i in (2, 3, 4, 5, 7)] == [
        collapsed, expanded, collapsed, expanded, expanded,
    ]
    assert all(e["foregroundHwnd"] == events[0]["foregroundHwnd"] for e in events)
    print(path.name, "ordinary Tab and Shift+Tab passed")

traces = sorted((root / "native-tab-unattributed").glob("*.probe.json"))
assert len(traces) == 2
for path in traces:
    record = json.loads(path.read_text(encoding="utf-8-sig"))
    events = record["events"]
    assert record["passed"]
    assert [e["focusedId"] for e in events] == ["sidebar.footer.status", "", "timeline", "", "sidebar.footer.status"]
    assert events[1]["focusedName"] == events[3]["focusedName"] == "Expand turn work"
    assert all(e["elements"][source] is None for e in events)
    print(path.name, "unattributed tab order passed")

traces = sorted((root / "native-expanded-recycle").glob("*.probe.json"))
assert len(traces) == 2
for path in traces:
    record = json.loads(path.read_text(encoding="utf-8-sig"))
    events = record["events"]
    assert record["passed"]
    assert all(e["elements"][source] is None for e in (events[6], events[7]))
    assert events[1]["elements"][source] == events[-1]["elements"][source]
    assert events[-1]["elements"][source]["itemStatus"] == expected["source-hover"][1]
    print(path.name, "expanded disclosure survived recycling")
